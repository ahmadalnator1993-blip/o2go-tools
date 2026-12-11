import Foundation
import WebKit
import UniformTypeIdentifiers

/// Serves the page the same way Android's WebViewAssetLoader does:
///   app://local/assets/*  -> bundle "Web" folder (index.html, fonts/…)
///   app://local/media/*   -> Documents/media (picked / recorded videos), with HTTP Range support for <video>.
final class SchemeHandler: NSObject, WKURLSchemeHandler {
    static let scheme = "app"
    static let base = "app://local"

    static let mediaDir: URL = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0].appendingPathComponent("media", isDirectory: true)

    static func ensureMediaDir() {
        do { try FileManager.default.createDirectory(at: mediaDir, withIntermediateDirectories: true) } catch { }
    }

    private var stopped = Set<ObjectIdentifier>()
    private let lock = NSLock()

    func webView(_ webView: WKWebView, start task: WKURLSchemeTask) {
        guard let url = task.request.url else { fail(task, 400); return }
        let path = url.path
        var file: URL?
        if path.hasPrefix("/assets/") {
            let rel = String(path.dropFirst("/assets/".count))
            if let web = Bundle.main.url(forResource: "Web", withExtension: nil) { file = web.appendingPathComponent(rel) }
        } else if path.hasPrefix("/media/") {
            let name = (String(path.dropFirst("/media/".count)) as NSString).lastPathComponent
            file = Self.mediaDir.appendingPathComponent(name)
        }
        guard let f = file, FileManager.default.fileExists(atPath: f.path) else { fail(task, 404); return }
        let id = ObjectIdentifier(task)
        DispatchQueue.global(qos: .userInitiated).async {
            self.serve(f, task: task, id: id)
        }
    }

    func webView(_ webView: WKWebView, stop task: WKURLSchemeTask) {
        lock.lock(); stopped.insert(ObjectIdentifier(task)); lock.unlock()
    }

    private func isStopped(_ id: ObjectIdentifier) -> Bool {
        lock.lock(); defer { lock.unlock() }
        return stopped.contains(id)
    }

    private func serve(_ f: URL, task: WKURLSchemeTask, id: ObjectIdentifier) {
        let size = (try? FileManager.default.attributesOfItem(atPath: f.path)[.size] as? NSNumber)?.int64Value ?? 0
        let mime = Self.mime(f)
        var status = 200
        var start: Int64 = 0, end: Int64 = max(0, size - 1)
        if let r = task.request.value(forHTTPHeaderField: "Range"), r.hasPrefix("bytes=") {
            let spec = r.dropFirst(6).split(separator: ",").first.map(String.init) ?? ""
            let parts = spec.split(separator: "-", omittingEmptySubsequences: false).map(String.init)
            if parts.count == 2 {
                if parts[0].isEmpty, let n = Int64(parts[1]) { start = max(0, size - n) }
                else {
                    start = Int64(parts[0]) ?? 0
                    if let e = Int64(parts[1]) { end = min(e, size - 1) }
                }
                status = 206
            }
        }
        // keep each answer reasonably small; the media loader asks for the rest
        let maxChunk: Int64 = 8 << 20
        if status == 206 && end - start + 1 > maxChunk { end = start + maxChunk - 1 }
        if status == 200 && mime.hasPrefix("video/") { status = 206; if end - start + 1 > maxChunk { end = start + maxChunk - 1 } }
        let len = max(0, end - start + 1)
        var headers = ["Content-Type": mime, "Content-Length": String(len), "Accept-Ranges": "bytes",
                       "Access-Control-Allow-Origin": "*", "Cache-Control": "no-cache"]
        if status == 206 { headers["Content-Range"] = "bytes \(start)-\(end)/\(size)" }
        var data = Data()
        do {
            let h = try FileHandle(forReadingFrom: f)
            try h.seek(toOffset: UInt64(start))
            data = try h.read(upToCount: Int(len)) ?? Data()
            try h.close()
        } catch { }
        DispatchQueue.main.async {
            if self.isStopped(id) { return }
            guard let resp = HTTPURLResponse(url: task.request.url!, statusCode: status, httpVersion: "HTTP/1.1", headerFields: headers) else { return }
            task.didReceive(resp)
            task.didReceive(data)
            task.didFinish()
        }
    }

    private func fail(_ task: WKURLSchemeTask, _ code: Int) {
        if let u = task.request.url, let r = HTTPURLResponse(url: u, statusCode: code, httpVersion: "HTTP/1.1", headerFields: [:]) {
            task.didReceive(r); task.didReceive(Data()); task.didFinish()
        } else {
            task.didFailWithError(NSError(domain: "tt", code: code))
        }
    }

    static func mime(_ f: URL) -> String {
        switch f.pathExtension.lowercased() {
        case "html": return "text/html; charset=utf-8"
        case "js": return "text/javascript"
        case "css": return "text/css"
        case "json": return "application/json"
        case "ttf": return "font/ttf"
        case "otf": return "font/otf"
        case "png": return "image/png"
        case "jpg", "jpeg": return "image/jpeg"
        case "mp4", "m4v": return "video/mp4"
        case "mov": return "video/quicktime"
        default: return UTType(filenameExtension: f.pathExtension)?.preferredMIMEType ?? "application/octet-stream"
        }
    }
}

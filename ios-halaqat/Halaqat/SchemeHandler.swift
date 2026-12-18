import Foundation
import WebKit
import UniformTypeIdentifiers

/// Serves the shared web UI from the app bundle the same way Android's WebViewAssetLoader does:
///   app://local/assets/*  -> bundle "Web" folder (index.html, app.js, app.css, catalog.json)
final class SchemeHandler: NSObject, WKURLSchemeHandler {
    static let scheme = "app"
    static let base = "app://local"

    func webView(_ webView: WKWebView, start task: WKURLSchemeTask) {
        guard let url = task.request.url, url.path.hasPrefix("/assets/"),
              let web = Bundle.main.url(forResource: "Web", withExtension: nil) else { fail(task, 404); return }
        let rel = String(url.path.dropFirst("/assets/".count))
        let f = web.appendingPathComponent(rel)
        guard f.standardizedFileURL.path.hasPrefix(web.standardizedFileURL.path),
              let data = try? Data(contentsOf: f) else { fail(task, 404); return }
        let headers = ["Content-Type": Self.mime(f), "Content-Length": String(data.count),
                       "Access-Control-Allow-Origin": "*", "Cache-Control": "no-cache"]
        guard let resp = HTTPURLResponse(url: url, statusCode: 200, httpVersion: "HTTP/1.1", headerFields: headers) else { fail(task, 500); return }
        task.didReceive(resp)
        task.didReceive(data)
        task.didFinish()
    }

    func webView(_ webView: WKWebView, stop task: WKURLSchemeTask) { }

    private func fail(_ task: WKURLSchemeTask, _ code: Int) {
        if let u = task.request.url, let r = HTTPURLResponse(url: u, statusCode: code, httpVersion: "HTTP/1.1", headerFields: [:]) {
            task.didReceive(r); task.didReceive(Data()); task.didFinish()
        } else {
            task.didFailWithError(NSError(domain: "halaqat", code: code))
        }
    }

    static func mime(_ f: URL) -> String {
        switch f.pathExtension.lowercased() {
        case "html": return "text/html; charset=utf-8"
        case "js": return "text/javascript; charset=utf-8"
        case "css": return "text/css; charset=utf-8"
        case "json": return "application/json; charset=utf-8"
        case "png": return "image/png"
        case "jpg", "jpeg": return "image/jpeg"
        case "mp4": return "video/mp4"
        default: return UTType(filenameExtension: f.pathExtension)?.preferredMIMEType ?? "application/octet-stream"
        }
    }
}

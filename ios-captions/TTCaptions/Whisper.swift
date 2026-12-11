import Foundation
import AVFoundation
import whisper

/// On-device speech-to-text with whisper.cpp — same pipeline and progress stages as the Android app:
/// model (download %), load, audio, run (%). Returns JSON {"language":"xx","words":[{w,start,end}]}.
final class Whisper {
    typealias Status = (_ stage: String, _ pct: Int) -> Void

    static let models: [(name: String, url: String, minSize: Int64)] = [
        ("ggml-small-q5_1.bin", "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin", 180_000_000),
        ("ggml-base-q5_1.bin", "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin", 55_000_000),
    ]

    static let dir: URL = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("whisper", isDirectory: true)

    private static var ctx: OpaquePointer?
    private static var loaded: String?
    private static let queue = DispatchQueue(label: "tt.whisper")

    static func modelReady() -> Bool {
        for m in models where size(of: dir.appendingPathComponent(m.name)) >= m.minSize { return true }
        return false
    }

    static func size(of f: URL) -> Int64 {
        guard let a = try? FileManager.default.attributesOfItem(atPath: f.path), let n = a[.size] as? NSNumber else { return 0 }
        return n.int64Value
    }

    /// Runs on a private serial queue; `done` gets the JSON string or an error message.
    static func transcribe(video: URL, lang: String, status: @escaping Status, done: @escaping (Result<String, Error>) -> Void) {
        queue.async {
            do { done(.success(try run(video: video, lang: lang, status: status))) }
            catch { done(.failure(error)) }
        }
    }

    private static func run(video: URL, lang: String, status: @escaping Status) throws -> String {
        let model = try ensureModel(status)
        if ctx == nil || loaded != model.lastPathComponent {
            if let c = ctx { whisper_free(c); ctx = nil }
            status("load", 0)
            var cp = whisper_context_default_params()
            cp.use_gpu = true
            ctx = whisper_init_from_file_with_params(model.path, cp)
            loaded = model.lastPathComponent
            if ctx == nil {
                removeFile(model); loaded = nil
                throw err("model load failed — try again")
            }
        }
        status("audio", 0)
        let pcm = try decode16k(video)
        if pcm.count < 1600 { throw err("no speech audio in this video") }
        status("run", 0)
        return try infer(pcm: pcm, lang: lang, status: status)
    }

    private final class ProgressBox { let f: Status; init(_ f: @escaping Status) { self.f = f } }

    private static func infer(pcm: [Float], lang: String, status: @escaping Status) throws -> String {
        guard let c = ctx else { throw err("model not loaded") }
        var wp = whisper_full_default_params(WHISPER_SAMPLING_GREEDY)
        let cores = ProcessInfo.processInfo.activeProcessorCount
        wp.n_threads = Int32(max(2, min(6, cores - 1)))
        wp.translate = false
        wp.detect_language = false
        wp.print_progress = false; wp.print_realtime = false; wp.print_special = false; wp.print_timestamps = false
        wp.token_timestamps = true
        wp.max_len = 1
        wp.split_on_word = true
        wp.suppress_blank = true
        wp.no_context = true
        let box = ProgressBox(status)
        let ud = Unmanaged.passRetained(box).toOpaque()
        defer { Unmanaged<ProgressBox>.fromOpaque(ud).release() }
        wp.progress_callback = { _, _, p, u in
            guard let u = u else { return }
            Unmanaged<ProgressBox>.fromOpaque(u).takeUnretainedValue().f("run", Int(p))
        }
        wp.progress_callback_user_data = ud
        let language = lang.isEmpty ? "auto" : lang
        let rc: Int32 = language.withCString { lp -> Int32 in
            wp.language = lp
            return pcm.withUnsafeBufferPointer { b in whisper_full(c, wp, b.baseAddress, Int32(b.count)) }
        }
        if rc != 0 { throw err("transcription failed") }
        return collect(c)
    }

    private static func collect(_ c: OpaquePointer) -> String {
        var words: [[String: Any]] = []
        let ns = whisper_full_n_segments(c)
        for i in 0..<ns {
            guard let tp = whisper_full_get_segment_text(c, i) else { continue }
            let s = String(cString: tp).trimmingCharacters(in: .whitespacesAndNewlines)
            if s.isEmpty || s.hasPrefix("[") || s.hasPrefix("(") { continue }
            let t0 = Double(whisper_full_get_segment_t0(c, i)) / 100.0
            var t1 = Double(whisper_full_get_segment_t1(c, i)) / 100.0
            if t1 <= t0 { t1 = t0 + 0.2 }
            words.append(["w": s, "start": (t0 * 100).rounded() / 100, "end": (t1 * 100).rounded() / 100])
        }
        let lid = whisper_full_lang_id(c)
        var language = ""
        if lid >= 0, let lp = whisper_lang_str(lid) { language = String(cString: lp) }
        let o: [String: Any] = ["language": language, "words": words]
        guard let d = try? JSONSerialization.data(withJSONObject: o), let js = String(data: d, encoding: .utf8) else { return "{\"language\":\"\",\"words\":[]}" }
        return js
    }

    /* ------------------------------------------------------------------ model download (resumable) */
    private static func ensureModel(_ status: @escaping Status) throws -> URL {
        makeDir(dir)
        for m in models where size(of: dir.appendingPathComponent(m.name)) >= m.minSize { return dir.appendingPathComponent(m.name) }
        var last: Error?
        for m in models {
            for attempt in 0..<4 {
                do { return try download(m.url, to: dir.appendingPathComponent(m.name), minSize: m.minSize, status: status) }
                catch { last = error; Thread.sleep(forTimeInterval: 1.5 * Double(attempt + 1)) }
            }
        }
        throw err("couldn't download the speech model — check the internet and try again (\(last?.localizedDescription ?? ""))")
    }

    private static func download(_ url: String, to dst: URL, minSize: Int64, status: @escaping Status) throws -> URL {
        let part = URL(fileURLWithPath: dst.path + ".part")
        let d = Downloader(url: URL(string: url)!, part: part, status: status)
        try d.run()
        if size(of: part) < minSize { throw err("incomplete download") }
        removeFile(dst)
        do { try FileManager.default.moveItem(at: part, to: dst) } catch { throw err("rename failed") }
        return dst
    }

    static func makeDir(_ u: URL) {
        do { try FileManager.default.createDirectory(at: u, withIntermediateDirectories: true) } catch { }
    }

    static func removeFile(_ u: URL) {
        if FileManager.default.fileExists(atPath: u.path) {
            do { try FileManager.default.removeItem(at: u) } catch { }
        }
    }

    static func err(_ m: String) -> NSError { NSError(domain: "tt", code: 1, userInfo: [NSLocalizedDescriptionKey: m]) }

    /* ------------------------------------------------------------------ audio -> 16 kHz mono float */
    static func decode16k(_ video: URL) throws -> [Float] {
        let asset = AVURLAsset(url: video)
        guard let track = asset.tracks(withMediaType: .audio).first else { throw err("this video has no audio") }
        let reader = try AVAssetReader(asset: asset)
        let out = AVAssetReaderTrackOutput(track: track, outputSettings: [
            AVFormatIDKey: kAudioFormatLinearPCM, AVSampleRateKey: 16000, AVNumberOfChannelsKey: 1,
            AVLinearPCMBitDepthKey: 32, AVLinearPCMIsFloatKey: true, AVLinearPCMIsNonInterleaved: false, AVLinearPCMIsBigEndianKey: false])
        out.alwaysCopiesSampleData = false
        reader.add(out)
        if !reader.startReading() { throw err("couldn't read the audio") }
        var pcm = [Float]()
        pcm.reserveCapacity(16000 * 60)
        while let sb = out.copyNextSampleBuffer() {
            guard let bb = CMSampleBufferGetDataBuffer(sb) else { continue }
            var len = 0
            var ptr: UnsafeMutablePointer<Int8>?
            if CMBlockBufferGetDataPointer(bb, atOffset: 0, lengthAtOffsetOut: nil, totalLengthOut: &len, dataPointerOut: &ptr) == kCMBlockBufferNoErr, let p = ptr {
                let n = len / 4
                p.withMemoryRebound(to: Float.self, capacity: n) { fp in
                    pcm.append(contentsOf: UnsafeBufferPointer(start: fp, count: n))
                }
            }
        }
        return pcm
    }
}

/// Streams a file to `<name>.part`, resuming with a Range header; reports % via status("model", pct).
final class Downloader: NSObject, URLSessionDataDelegate {
    private let url: URL, part: URL, status: Whisper.Status
    private var handle: FileHandle?
    private var have: Int64 = 0, total: Int64 = 0, done: Int64 = 0
    private var lastPct = -1
    private var error: Error?
    private let sem = DispatchSemaphore(value: 0)

    init(url: URL, part: URL, status: @escaping Whisper.Status) { self.url = url; self.part = part; self.status = status }

    func run() throws {
        have = Whisper.size(of: part)
        if !FileManager.default.fileExists(atPath: part.path) { FileManager.default.createFile(atPath: part.path, contents: nil) }
        var req = URLRequest(url: url, timeoutInterval: 60)
        if have > 0 { req.setValue("bytes=\(have)-", forHTTPHeaderField: "Range") }
        let cfg = URLSessionConfiguration.default
        cfg.timeoutIntervalForResource = 3600
        let s = URLSession(configuration: cfg, delegate: self, delegateQueue: nil)
        s.dataTask(with: req).resume()
        sem.wait()
        s.finishTasksAndInvalidate()
        closeHandle()
        if let e = error { throw e }
    }

    private func closeHandle() {
        if let h = handle {
            do { try h.close() } catch { }
            handle = nil
        }
    }

    func urlSession(_ session: URLSession, dataTask: URLSessionDataTask, didReceive response: URLResponse, completionHandler: @escaping (URLSession.ResponseDisposition) -> Void) {
        let code = (response as? HTTPURLResponse)?.statusCode ?? 0
        if code == 200 { have = 0 }
        else if code != 206 { error = Whisper.err("HTTP \(code)"); completionHandler(.cancel); return }
        let len = response.expectedContentLength
        total = len > 0 ? len + have : 0
        done = have
        do {
            let h = try FileHandle(forWritingTo: part)
            try h.truncate(atOffset: UInt64(have))
            try h.seek(toOffset: UInt64(have))
            handle = h
            completionHandler(.allow)
        } catch {
            self.error = error; completionHandler(.cancel)
        }
    }

    func urlSession(_ session: URLSession, dataTask: URLSessionDataTask, didReceive data: Data) {
        guard let h = handle else { return }
        do { try h.write(contentsOf: data) } catch { self.error = error; dataTask.cancel(); return }
        done += Int64(data.count)
        let pct = total > 0 ? Int(done * 100 / total) : 0
        if pct != lastPct { lastPct = pct; status("model", pct) }
    }

    func urlSession(_ session: URLSession, task: URLSessionTask, didCompleteWithError e: Error?) {
        if let e = e, error == nil { error = e }
        sem.signal()
    }
}

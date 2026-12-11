import Foundation
import MLKitTranslate
import MLKitCommon

/// On-device translation with Google ML Kit (same engine and language codes as the Android app).
/// Language models (~30 MB each) download once, then work offline.
enum Translate {
    typealias Progress = (String) -> Void

    static func run(from: String, to: String, texts: [String], progress: @escaping Progress, done: @escaping (Result<[String], Error>) -> Void) {
        let all = TranslateLanguage.allLanguages()
        let src = TranslateLanguage(rawValue: from), dst = TranslateLanguage(rawValue: to)
        guard all.contains(src) else { done(.failure(Whisper.err("unsupported source language: \(from)"))); return }
        guard all.contains(dst) else { done(.failure(Whisper.err("unsupported target language: \(to)"))); return }
        if src == dst { done(.success(texts)); return }
        let tr = Translator.translator(options: TranslatorOptions(sourceLanguage: src, targetLanguage: dst))
        progress("model")
        let cond = ModelDownloadConditions(allowsCellularAccess: true, allowsBackgroundDownloading: true)
        tr.downloadModelIfNeeded(with: cond) { error in
            if let e = error { done(.failure(e)); return }
            step(tr, texts, [String](repeating: "", count: texts.count), 0, progress, done)
        }
    }

    private static func step(_ tr: Translator, _ input: [String], _ out: [String], _ i: Int, _ progress: @escaping Progress, _ done: @escaping (Result<[String], Error>) -> Void) {
        if i >= input.count { done(.success(out)); return }
        let text = input[i].trimmingCharacters(in: .whitespacesAndNewlines)
        if text.isEmpty { step(tr, input, out, i + 1, progress, done); return }
        tr.translate(text) { result, error in
            if let e = error { done(.failure(e)); return }
            var next = out
            next[i] = result ?? ""
            if i % 3 == 0 { progress("\(i + 1)/\(input.count)") }
            step(tr, input, next, i + 1, progress, done)
        }
    }
}

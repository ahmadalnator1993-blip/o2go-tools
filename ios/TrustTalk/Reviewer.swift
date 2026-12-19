import UIKit
import AVFoundation
import CoreImage

/// Review screen after recording (same page as Android). The take was recorded without the colour look: it plays here with the look
/// applied live (Core Image video composition), the voice effect plays live from the clean mic track (effect units you can change while
/// it plays), there is a seek position, and export bakes both into the final video.
final class Reviewer: NSObject {
    typealias JS = (String) -> Void
    private let js: JS
    private weak var cam: CamEngine?
    let view = UIView()
    private let playerLayer = AVPlayerLayer()
    private var player: AVPlayer?
    private var item: AVPlayerItem?
    private var timeObs: Any?
    private let lock = NSLock()
    private var P: [String: Any] = [:]
    private var lutName = "", lut: CIFilter?
    private let mark = CamEngine.makeMark()
    private var dur = 0.0, playing = false, panel: CGFloat = 0, base = ""
    private(set) var isOpen = false
    private var exporting = false
    // live voice
    private let eng = AVAudioEngine(), node = AVAudioPlayerNode()
    private let eq = AVAudioUnitEQ(numberOfBands: 1), dist = AVAudioUnitDistortion(), delay = AVAudioUnitDelay(), reverb = AVAudioUnitReverb()
    private var file: AVAudioFile?, startFrame: AVAudioFramePosition = 0, sr = 48000.0
    private var fx = "studio", wet = 30, preset = "", audioOk = false, refreshing = false

    init(js: @escaping JS, cam: CamEngine) {
        self.js = js; self.cam = cam
        super.init()
        view.backgroundColor = .black; view.isHidden = true; view.isUserInteractionEnabled = false
        playerLayer.videoGravity = .resizeAspect
        view.layer.addSublayer(playerLayer)
        [eq, dist, delay, reverb].forEach { eng.attach($0) }
        eng.attach(node)
        NotificationCenter.default.addObserver(forName: UIApplication.didEnterBackgroundNotification, object: nil, queue: .main) { [weak self] _ in self?.play(false) }
    }

    static func baseOf(_ name: String) -> String {
        ((name as NSString).lastPathComponent).replacingOccurrences(of: #"(_fx\d+|_ex\d+|_raw)?\.mp4$"#, with: "", options: .regularExpression)
    }

    func layout() {
        let b = view.bounds, h = b.height * (1 - panel), pad = min(b.width, h) * 0.02
        CATransaction.begin(); CATransaction.setDisableActions(true)
        playerLayer.frame = CGRect(x: pad, y: pad, width: b.width - pad * 2, height: max(40, h - pad * 2))
        CATransaction.commit()
    }

    /* ------------------------------------------------------------ open / close */
    func open(_ json: String) {
        close()
        guard let d = json.data(using: .utf8), let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else { fail("json"); return }
        base = Self.baseOf(o["name"] as? String ?? "")
        setLook(o["look"] as? [String: Any] ?? [:])
        fx = o["fx"] as? String ?? "studio"; wet = (o["wet"] as? NSNumber)?.intValue ?? 30
        panel = CGFloat((o["panel"] as? NSNumber)?.doubleValue ?? 0)
        let raw = CamEngine.recDir.appendingPathComponent(base + "_raw.mp4")
        guard FileManager.default.fileExists(atPath: raw.path) else { fail("missing"); return }
        isOpen = true; view.isHidden = false; layout()
        let asset = AVURLAsset(url: raw)
        let it = AVPlayerItem(asset: asset)
        it.videoComposition = composition(asset)
        let pl = AVPlayer(playerItem: it); pl.isMuted = true; pl.actionAtItemEnd = .pause
        player = pl; item = it; playerLayer.player = pl
        dur = CMTimeGetSeconds(asset.duration); if !dur.isFinite { dur = 0 }
        NotificationCenter.default.addObserver(self, selector: #selector(ended), name: .AVPlayerItemDidPlayToEndTime, object: it)
        timeObs = pl.addPeriodicTimeObserver(forInterval: CMTime(value: 15, timescale: 100), queue: .main) { [weak self] _ in self?.tick() }
        let vt = asset.tracks(withMediaType: .video).first
        let sz = vt.map { $0.naturalSize.applying($0.preferredTransform) } ?? CGSize(width: 1080, height: 1920)
        DispatchQueue.global(qos: .userInitiated).async {
            let ok = self.prepareAudio()
            DispatchQueue.main.async {
                self.audioOk = ok
                self.js("window.onEd && onEd({ok:true,dur:\(Int(self.dur * 1000)),w:\(Int(abs(sz.width))),h:\(Int(abs(sz.height))),audio:\(ok)})")
                self.pos()
            }
        }
    }

    private func fail(_ e: String) { js("window.onEd && onEd({ok:false,err:'\(e)'})") }

    func close() {
        guard isOpen else { return }
        isOpen = false; playing = false
        if let o = timeObs { player?.removeTimeObserver(o); timeObs = nil }
        NotificationCenter.default.removeObserver(self, name: .AVPlayerItemDidPlayToEndTime, object: nil)
        player?.pause(); playerLayer.player = nil; player = nil; item = nil
        node.stop(); eng.stop(); file = nil
        view.isHidden = true
    }

    private func setLook(_ p: [String: Any]) {
        let ln = p["lut"] as? String ?? ""
        var f = lut
        if ln != lutName { f = CamEngine.loadLut(ln) }
        lock.lock(); P = p; lutName = ln; lut = f; lock.unlock()
    }

    private func composition(_ asset: AVAsset) -> AVVideoComposition {
        AVMutableVideoComposition(asset: asset) { [weak self] req in
            guard let s = self else { req.finish(with: req.sourceImage, context: nil); return }
            s.lock.lock(); let p = s.P, l = s.lut; s.lock.unlock()
            let src = req.sourceImage, e = src.extent
            let img = CamEngine.applyLook(src.transformed(by: CGAffineTransform(translationX: -e.minX, y: -e.minY)), p: p, lut: l, mark: s.mark, W: e.width, H: e.height)
            req.finish(with: img, context: nil)
        }
    }

    /* ------------------------------------------------------------ controls from the page */
    func params(_ json: String) {
        guard let d = json.data(using: .utf8), let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else { return }
        setLook(o)
        if !playing { refresh() }
    }

    /// redraw the paused frame with the new look
    private func refresh() {
        guard let pl = player, !refreshing else { return }
        refreshing = true
        pl.seek(to: pl.currentTime(), toleranceBefore: .zero, toleranceAfter: .zero) { [weak self] _ in DispatchQueue.main.async { self?.refreshing = false } }
    }

    func setPanel(_ f: CGFloat) { panel = max(0, min(0.8, f)); layout() }

    func setFx(_ f: String, _ w: Int) { fx = f; wet = w; applyFx() }

    func play(_ on: Bool) {
        guard let pl = player, !(exporting && on) else { return }
        if on {
            if CMTimeGetSeconds(pl.currentTime()) >= dur - 0.08 { pl.seek(to: .zero, toleranceBefore: .zero, toleranceAfter: .zero) }
            pl.play(); playing = true
            startAudio(at: CMTimeGetSeconds(pl.currentTime()))
        } else {
            pl.pause(); playing = false; node.stop()
        }
        pos()
    }

    func seek(_ ms: Double) {
        guard let pl = player else { return }
        let t = max(0, min(dur, ms / 1000))
        pl.seek(to: CMTime(seconds: t, preferredTimescale: 600), toleranceBefore: .zero, toleranceAfter: .zero) { [weak self] _ in
            DispatchQueue.main.async { guard let s = self else { return }; if s.playing { s.startAudio(at: t) }; s.pos() }
        }
    }

    @objc private func ended() { playing = false; node.stop(); pos() }

    private func tick() {
        guard let pl = player else { return }
        if playing, audioOk, let at = audioTime() {
            let v = CMTimeGetSeconds(pl.currentTime())
            if abs(at - v) > 0.09 { startAudio(at: v) }   // keep the voice on the lips
        }
        pos()
    }

    private func pos() {
        let t = player.map { CMTimeGetSeconds($0.currentTime()) } ?? 0
        js("window.onEdPos && onEdPos({t:\(Int((t.isFinite ? t : 0) * 1000)),d:\(Int(dur * 1000)),p:\(playing)})")
    }

    /* ------------------------------------------------------------ live voice */
    private func prepareAudio() -> Bool {
        guard let cam = cam, let samples = cam.cleanSamples(base: base), !samples.isEmpty else { return false }
        let url = CamEngine.recDir.appendingPathComponent(base + "_clean.caf")
        let fmt = AVAudioFormat(standardFormatWithSampleRate: 48000, channels: 1)!
        do {
            try? FileManager.default.removeItem(at: url)
            let f = try AVAudioFile(forWriting: url, settings: fmt.settings)
            let buf = AVAudioPCMBuffer(pcmFormat: fmt, frameCapacity: AVAudioFrameCount(samples.count))!
            buf.frameLength = AVAudioFrameCount(samples.count)
            samples.withUnsafeBufferPointer { buf.floatChannelData![0].update(from: $0.baseAddress!, count: samples.count) }
            try f.write(from: buf)
        } catch { return false }
        guard let rf = try? AVAudioFile(forReading: url) else { return false }
        let pf = rf.processingFormat
        sr = pf.sampleRate
        DispatchQueue.main.sync {
            file = rf
            eng.disconnectNodeOutput(node); [eq, dist, delay, reverb].forEach { eng.disconnectNodeOutput($0) }
            eng.connect(node, to: eq, format: pf); eng.connect(eq, to: dist, format: pf); eng.connect(dist, to: delay, format: pf)
            eng.connect(delay, to: reverb, format: pf); eng.connect(reverb, to: eng.mainMixerNode, format: pf)
            eq.bands[0].filterType = .bandPass; eq.bands[0].frequency = 1400; eq.bands[0].bandwidth = 1.5; eq.bands[0].bypass = false
            dist.loadFactoryPreset(.speechRadioTower)
            delay.delayTime = 0.28; delay.feedback = 35; delay.lowPassCutoff = 4000
            preset = ""
            applyFx()
            try? AVAudioSession.sharedInstance().setCategory(.playback, mode: .moviePlayback, options: [])
            try? AVAudioSession.sharedInstance().setActive(true)
            eng.prepare()
        }
        return true
    }

    private func applyFx() {
        let w = Float(wet)
        eq.bypass = fx != "radio"; dist.bypass = fx != "radio"; dist.wetDryMix = min(100, w)
        delay.bypass = fx != "echo"; delay.wetDryMix = min(100, w)
        let rv = fx == "studio" || fx == "stage"
        reverb.bypass = !rv
        if rv {
            if preset != fx { reverb.loadFactoryPreset(fx == "studio" ? .smallRoom : .largeHall); preset = fx }
            reverb.wetDryMix = min(100, w * (fx == "studio" ? 1.1 : 1.2))
        }
    }

    private func startAudio(at t: Double) {
        guard audioOk, let f = file else { return }
        node.stop()
        let f0 = AVAudioFramePosition(max(0, t) * sr)
        guard f0 < f.length else { return }
        node.scheduleSegment(f, startingFrame: f0, frameCount: AVAudioFrameCount(f.length - f0), at: nil)
        startFrame = f0
        if !eng.isRunning { try? eng.start() }
        node.play()
    }

    private func audioTime() -> Double? {
        guard node.isPlaying, let nt = node.lastRenderTime, let pt = node.playerTime(forNodeTime: nt) else { return nil }
        return Double(startFrame + pt.sampleTime) / sr
    }

    /* ------------------------------------------------------------ export */
    func export(_ json: String) {
        guard !exporting, let cam = cam, let d = json.data(using: .utf8), let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else { return }
        play(false)
        exporting = true
        let b = Self.baseOf(o["name"] as? String ?? base + ".mp4")
        let look = o["look"] as? [String: Any] ?? [:]
        let f = o["fx"] as? String ?? "studio", w = (o["wet"] as? NSNumber)?.intValue ?? 30, idx = (o["idx"] as? NSNumber)?.intValue ?? 1
        js("window.onEdExport && onEdExport({progress:2})")
        cam.reFxBase(b, fx: f, wet: w, idx: idx) { [weak self] voiced in
            guard let s = self else { return }
            guard let v = voiced else { s.exportDone(nil); return }
            if CamEngine.lookIsIdentity(look) { s.exportDone(v); return }
            s.js("window.onEdExport && onEdExport({progress:25})")
            let asset = AVURLAsset(url: v)
            let out = CamEngine.recDir.appendingPathComponent(b + "_ex\(idx).mp4")
            try? FileManager.default.removeItem(at: out)
            let lf = CamEngine.loadLut(look["lut"] as? String ?? ""), mk = s.mark
            let comp = AVMutableVideoComposition(asset: asset) { req in
                let src = req.sourceImage, e = src.extent
                req.finish(with: CamEngine.applyLook(src.transformed(by: CGAffineTransform(translationX: -e.minX, y: -e.minY)), p: look, lut: lf, mark: mk, W: e.width, H: e.height), context: nil)
            }
            guard let ex = AVAssetExportSession(asset: asset, presetName: AVAssetExportPresetHighestQuality) else { s.exportDone(nil); return }
            ex.outputURL = out; ex.outputFileType = .mp4; ex.videoComposition = comp
            let timer = DispatchSource.makeTimerSource(queue: .main)
            timer.schedule(deadline: .now() + 0.3, repeating: 0.3)
            timer.setEventHandler { s.js("window.onEdExport && onEdExport({progress:\(25 + Int(ex.progress * 74))})") }
            timer.resume()
            ex.exportAsynchronously {
                timer.cancel()
                s.exportDone(ex.status == .completed ? out : nil)
            }
        }
    }

    private func exportDone(_ url: URL?) {
        DispatchQueue.main.async {
            self.exporting = false
            if let u = url { self.js("window.onEdExport && onEdExport({ok:true,name:'\(u.lastPathComponent)',url:'\(u.absoluteString)'})") }
            else { self.js("window.onEdExport && onEdExport({ok:false})") }
        }
    }
}

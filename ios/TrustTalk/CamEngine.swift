import UIKit
import AVFoundation
import CoreImage
import CoreImage.CIFilterBuiltins
import MetalKit
import Photos

/// Native camera engine for iOS: AVCaptureSession (front camera, up to 60 fps / 4K) -> Core Image filters
/// -> Metal preview behind the transparent WKWebView + AVAssetWriter recording. Voice effects and sound effects
/// are applied after recording (offline AVAudioEngine render) and muxed back without re-encoding the video.
/// Plain Metal-backed view we fully control (MTKView kept its own drawable and blocked ours).
final class PreviewView: UIView {
    override class var layerClass: AnyClass { CAMetalLayer.self }
    var metal: CAMetalLayer { layer as! CAMetalLayer }
    private let sizeLock = NSLock()
    private var _size = CGSize.zero
    var drawableSize: CGSize { sizeLock.lock(); defer { sizeLock.unlock() }; return _size }
    override func layoutSubviews() {
        super.layoutSubviews()
        let sc = min(UIScreen.main.scale, 2)
        contentScaleFactor = sc
        let sz = CGSize(width: (bounds.width * sc).rounded(), height: (bounds.height * sc).rounded())
        if sz.width > 0, sz.height > 0 { metal.drawableSize = sz; sizeLock.lock(); _size = sz; sizeLock.unlock() }
    }
}

final class CamEngine: NSObject, AVCaptureVideoDataOutputSampleBufferDelegate, AVCaptureAudioDataOutputSampleBufferDelegate {
    typealias JS = (String) -> Void
    private let js: JS
    let preview: PreviewView
    private var metalLayer: CAMetalLayer!
    private var previewFails = 0
    private let device = MTLCreateSystemDefaultDevice()!
    private lazy var queue = device.makeCommandQueue()!
    private lazy var ci = CIContext(mtlDevice: device, options: [.cacheIntermediates: false])
    private let session = AVCaptureSession()
    private let videoQ = DispatchQueue(label: "tt.video")
    private let audioQ = DispatchQueue(label: "tt.audio")
    private let setupQ = DispatchQueue(label: "tt.setup", qos: .userInitiated)
    private let previewQ = DispatchQueue(label: "tt.preview", qos: .userInteractive)
    private var previewBusy = false
    private var camDevice: AVCaptureDevice?
    private(set) var camFps = 30
    private var outW = 1080, outH = 1920
    private var latest: CIImage?
    private let lock = NSLock()

    // params from JS
    private var P: [String: Any] = [:]
    private var lutName = "", lutFilter: CIFilter?
    var fx = "studio", wet = 30

    // recording
    private var writer: AVAssetWriter?
    private var vIn: AVAssetWriterInput?, aIn: AVAssetWriterInput?
    private var adaptor: AVAssetWriterInputPixelBufferAdaptor?
    private(set) var recording = false
    private var started = false, paused = false
    private var pauseStart = CMTime.invalid, pauseTotal = CMTime.zero, lastPts = CMTime.zero
    private var recURL: URL?
    private var sfxEvents: [(Double, [Float])] = []
    private var recStartPts = CMTime.invalid

    // stats
    private var frames = 0, fpsT0 = CACurrentMediaTime()
    private var meterT = CACurrentMediaTime(), peak: Float = 0
    private var snapReq = false
    private lazy var mark: CIImage = Self.makeMark()

    static let recDir: URL = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0].appendingPathComponent("rec", isDirectory: true)
    static func ensureRecDir() {
        do { try FileManager.default.createDirectory(at: recDir, withIntermediateDirectories: true) } catch { }
    }

    init(js: @escaping JS) {
        self.js = js
        preview = PreviewView(frame: .zero)
        super.init()
        metalLayer = preview.metal
        metalLayer.device = device
        metalLayer.pixelFormat = .bgra8Unorm
        metalLayer.framebufferOnly = false
        metalLayer.isOpaque = true
        preview.backgroundColor = .black
        preview.isHidden = true
        NotificationCenter.default.addObserver(forName: UIApplication.didEnterBackgroundNotification, object: nil, queue: .main) { [weak self] _ in
            guard let s = self, s.session.isRunning else { return }
            s.close(); s.js("window.onCamLost && onCamLost()")
        }
    }

    /* ---------------------------------------------------------------- capabilities */
    static func frontCamera() -> AVCaptureDevice? {
        AVCaptureDevice.default(.builtInWideAngleCamera, for: .video, position: .front)
    }

    static func pcm16(_ d: Data) -> [Float] {
        let n = d.count / 2
        var out = [Float](repeating: 0, count: n)
        let bytes = [UInt8](d)
        for i in 0..<n { out[i] = Float(Int16(bitPattern: UInt16(bytes[2 * i]) | (UInt16(bytes[2 * i + 1]) << 8))) / 32768 }
        return out
    }

    static func caps() -> String {
        guard let d = frontCamera() else { return "{\"ok\":false}" }
        var f1080 = 0, f4k = 0, uhd = false
        for f in d.formats {
            let dim = CMVideoFormatDescriptionGetDimensions(f.formatDescription)
            let hi = max(dim.width, dim.height), lo = min(dim.width, dim.height)
            guard hi * 9 == lo * 16 else { continue }
            let maxR = Int(f.videoSupportedFrameRateRanges.map { $0.maxFrameRate }.max() ?? 30)
            if lo >= 1080 { f1080 = max(f1080, min(maxR, 60)) }
            if lo >= 2160 { uhd = true; f4k = max(f4k, min(maxR, 60)) }
        }
        return "{\"ok\":true,\"fps1080\":\(f1080),\"uhd\":\(uhd),\"fps4k\":\(f4k)}"
    }

    /* ---------------------------------------------------------------- open / close */
    func open(_ opt: [String: Any]) {
        outW = opt["w"] as? Int ?? 1080; outH = opt["h"] as? Int ?? 1920
        let wantFps = opt["fps"] as? Int ?? 30
        let go = {
            AVCaptureDevice.requestAccess(for: .audio) { aOk in
                DispatchQueue.main.async {
                    guard AVCaptureDevice.authorizationStatus(for: .video) == .authorized, aOk else {
                        self.js("window.onCam && onCam({ok:false,err:'perm'})"); return
                    }
                    self.setupQ.async { self.configure(wantFps: wantFps) }   // heavy: keep off the main thread
                }
            }
        }
        switch AVCaptureDevice.authorizationStatus(for: .video) {
        case .authorized: go()
        case .notDetermined: AVCaptureDevice.requestAccess(for: .video) { _ in go() }
        default: js("window.onCam && onCam({ok:false,err:'perm'})")
        }
    }

    private func configure(wantFps: Int) {
        guard let d = Self.frontCamera() else { js("window.onCam && onCam({ok:false,err:'nocam'})"); return }
        camDevice = d
        session.beginConfiguration()
        session.inputs.forEach { session.removeInput($0) }
        session.outputs.forEach { session.removeOutput($0) }
        session.sessionPreset = .inputPriority
        do {
            let vi = try AVCaptureDeviceInput(device: d); if session.canAddInput(vi) { session.addInput(vi) }
            if let mic = AVCaptureDevice.default(for: .audio) {
                let ai = try AVCaptureDeviceInput(device: mic); if session.canAddInput(ai) { session.addInput(ai) }
            }
        } catch { session.commitConfiguration(); js("window.onCam && onCam({ok:false,err:'input'})"); return }

        // pick the smallest 16:9 format that covers the output size at the wanted fps (falls back to 30)
        let longSide = Int32(max(outW, outH))
        func pick(_ fps: Double) -> AVCaptureDevice.Format? {
            let ok = d.formats.filter { f in
                let dim = CMVideoFormatDescriptionGetDimensions(f.formatDescription)
                let hi = max(dim.width, dim.height), lo = min(dim.width, dim.height)
                return hi * 9 == lo * 16 && f.videoSupportedFrameRateRanges.contains { $0.maxFrameRate >= fps - 0.5 }
            }
            let dims = { (f: AVCaptureDevice.Format) -> Int32 in let x = CMVideoFormatDescriptionGetDimensions(f.formatDescription); return max(x.width, x.height) }
            return ok.filter { dims($0) >= longSide }.min { dims($0) < dims($1) } ?? ok.max { dims($0) < dims($1) }
        }
        var fps = Double(wantFps >= 60 ? 60 : 30)
        var fmt = pick(fps)
        if fmt == nil { fps = 30; fmt = pick(30) }
        if let f = fmt {
            do {
                try d.lockForConfiguration()
                d.activeFormat = f
                let dur = CMTime(value: 1, timescale: CMTimeScale(fps))
                d.activeVideoMinFrameDuration = dur; d.activeVideoMaxFrameDuration = dur
                if d.isFocusModeSupported(.continuousAutoFocus) { d.focusMode = .continuousAutoFocus }
                d.unlockForConfiguration()
            } catch { }
        }
        camFps = Int(fps)

        let vo = AVCaptureVideoDataOutput()
        vo.videoSettings = [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA]
        vo.alwaysDiscardsLateVideoFrames = true
        vo.setSampleBufferDelegate(self, queue: videoQ)
        if session.canAddOutput(vo) { session.addOutput(vo) }
        if let c = vo.connection(with: .video) {
            if #available(iOS 17.0, *) { if c.isVideoRotationAngleSupported(90) { c.videoRotationAngle = 90 } }
            else if c.isVideoOrientationSupported { c.videoOrientation = .portrait }
            if c.isVideoMirroringSupported { c.automaticallyAdjustsVideoMirroring = false; c.isVideoMirrored = false }
        }
        let ao = AVCaptureAudioDataOutput()
        ao.setSampleBufferDelegate(self, queue: audioQ)
        if session.canAddOutput(ao) { session.addOutput(ao) }
        session.commitConfiguration()

        try? AVAudioSession.sharedInstance().setCategory(.playAndRecord, mode: .videoRecording, options: [.defaultToSpeaker, .allowBluetooth])
        try? AVAudioSession.sharedInstance().setActive(true)

        DispatchQueue.main.async { self.preview.isHidden = false; self.preview.setNeedsLayout() }
        DispatchQueue.global(qos: .userInitiated).async {
            self.session.startRunning()
            self.js("window.onCam && onCam({ok:true,camFps:\(self.camFps),w:\(self.outW),h:\(self.outH)})")
        }
    }

    func close() {
        if recording { stop(report: false) }
        DispatchQueue.global().async { if self.session.isRunning { self.session.stopRunning() } }
        DispatchQueue.main.async { self.preview.isHidden = true }
        lock.lock(); latest = nil; lock.unlock()
    }

    func params(_ json: String) {
        guard let d = json.data(using: .utf8), let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else { return }
        lock.lock(); P = o; lock.unlock()
        let ln = o["lut"] as? String ?? ""
        if ln != lutName { lutName = ln; let f = Self.loadLut(ln); lock.lock(); lutFilter = f; lock.unlock() }
        if let f = o["fx"] as? String { fx = f }
        if let w = o["wet"] as? Int { wet = w }
    }

    /* ---------------------------------------------------------------- image pipeline */
    static func webDir() -> URL { FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0].appendingPathComponent("Web") }

    static func loadLut(_ name: String) -> CIFilter? {
        guard !name.isEmpty, let img = UIImage(contentsOfFile: webDir().appendingPathComponent("luts/\(name).png").path)?.cgImage else { return nil }
        let w = img.width, h = img.height
        guard w == 512, h == 512 else { return nil }
        var px = [UInt8](repeating: 0, count: w * h * 4)
        let ctx = CGContext(data: &px, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        ctx.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
        let n = 64; var cube = [Float](repeating: 0, count: n * n * n * 4)
        for b in 0..<n { for g in 0..<n { for r in 0..<n {
            let tx = (b % 8) * 64 + r, ty = (b / 8) * 64 + g
            let i = (ty * w + tx) * 4, o = ((b * n + g) * n + r) * 4
            cube[o] = Float(px[i]) / 255; cube[o + 1] = Float(px[i + 1]) / 255; cube[o + 2] = Float(px[i + 2]) / 255; cube[o + 3] = 1
        } } }
        let f = CIFilter(name: "CIColorCubeWithColorSpace")!
        f.setValue(n, forKey: "inputCubeDimension")
        f.setValue(Data(bytes: cube, count: cube.count * 4), forKey: "inputCubeData")
        f.setValue(CGColorSpace(name: CGColorSpace.sRGB), forKey: "inputColorSpace")
        return f
    }

    static func makeMark() -> CIImage {
        let r = UIGraphicsImageRenderer(size: CGSize(width: 420, height: 96))
        let im = r.image { c in
            UIColor(white: 0, alpha: 0.42).setFill(); UIBezierPath(roundedRect: CGRect(x: 2, y: 2, width: 416, height: 92), cornerRadius: 46).fill()
            UIColor(red: 1, green: 0.84, blue: 0, alpha: 1).setFill(); UIBezierPath(ovalIn: CGRect(x: 26, y: 22, width: 52, height: 52)).fill()
            ("TT" as NSString).draw(at: CGPoint(x: 37, y: 34), withAttributes: [.font: UIFont.boldSystemFont(ofSize: 24), .foregroundColor: UIColor(white: 0.07, alpha: 1)])
            ("TrustTalk" as NSString).draw(at: CGPoint(x: 92, y: 24), withAttributes: [.font: UIFont.boldSystemFont(ofSize: 40), .foregroundColor: UIColor.white])
        }
        return CIImage(image: im) ?? CIImage.empty()
    }

    private func num(_ k: String, _ d: Double) -> Double { lock.lock(); defer { lock.unlock() }; return (P[k] as? NSNumber)?.doubleValue ?? d }

    /// camera frame -> filtered image filling W x H (cover), optional watermark
    private func render(_ src: CIImage, W: CGFloat, H: CGFloat, neutral: Bool = false) -> CIImage {
        lock.lock(); let p = P; lock.unlock()
        var img = src
        let mirror = (p["mirror"] as? Bool) ?? true
        let rot = Int(num("rot", 0)) % 360
        if rot != 0 { img = img.transformed(by: CGAffineTransform(rotationAngle: -CGFloat(rot) * .pi / 180)) }
        if mirror { img = img.transformed(by: CGAffineTransform(scaleX: -1, y: 1)) }
        img = img.transformed(by: CGAffineTransform(translationX: -img.extent.minX, y: -img.extent.minY))
        let zoom = neutral ? 1.7 : CGFloat(num("zoom", 1))
        let s = max(W / img.extent.width, H / img.extent.height) * zoom
        img = img.transformed(by: CGAffineTransform(scaleX: s, y: s))
        let ox = (img.extent.width - W) / 2, oy = (img.extent.height - H) / 2
        img = img.transformed(by: CGAffineTransform(translationX: -ox, y: -oy)).cropped(to: CGRect(x: 0, y: 0, width: W, height: H))
        if neutral { return img }

        let base = img
        let sm = num("sm", 0)
        if sm > 0.01 {
            let q: CGFloat = 0.25
            let small = img.transformed(by: CGAffineTransform(scaleX: q, y: q))
            let blur = small.clampedToExtent().applyingGaussianBlur(sigma: Double(W * q) / 360 * 2.2)
                .transformed(by: CGAffineTransform(scaleX: 1 / q, y: 1 / q)).cropped(to: img.extent)
            let d = CIFilter.dissolveTransition(); d.inputImage = img; d.targetImage = blur; d.time = Float(min(0.85, sm * 1.3))
            img = d.outputImage ?? img
        }
        lock.lock(); let lutProto = lutFilter; lock.unlock()
        if let lf = lutProto?.copy() as? CIFilter { lf.setValue(img, forKey: kCIInputImageKey); img = lf.outputImage ?? img }
        let cc = CIFilter.colorControls(); cc.inputImage = img
        cc.brightness = Float(num("bri", 1) - 1) * 0.5; cc.contrast = Float(num("con", 1)); cc.saturation = Float(num("sat", 1))
        img = cc.outputImage ?? img
        let warm = num("warm", 0)
        if abs(warm) > 0.005 {
            let t = CIFilter.temperatureAndTint(); t.inputImage = img
            t.neutral = CIVector(x: 6500, y: 0); t.targetNeutral = CIVector(x: CGFloat(6500 + warm * 4000), y: 0)
            img = t.outputImage ?? img
        }
        let sharp = num("sharp", 0)
        if sharp > 0 { let f = CIFilter.sharpenLuminance(); f.inputImage = img; f.sharpness = Float(sharp * 0.8); img = f.outputImage ?? img }
        let vig = num("vig", 0)
        if vig > 0 { let v = CIFilter.vignette(); v.inputImage = img; v.intensity = Float(vig * 1.6); v.radius = Float(min(W, H) / 120); img = v.outputImage ?? img }
        let inten = num("int", 1)
        if inten < 0.99 { let d = CIFilter.dissolveTransition(); d.inputImage = base; d.targetImage = img; d.time = Float(inten); img = d.outputImage ?? img }
        img = img.cropped(to: CGRect(x: 0, y: 0, width: W, height: H))
        if (p["mark"] as? Bool) ?? true {
            let mw = W * 0.30, sc = mw / mark.extent.width
            let m = mark.transformed(by: CGAffineTransform(scaleX: sc, y: sc)).transformed(by: CGAffineTransform(translationX: W * 0.04, y: H * 0.045))
            img = m.composited(over: img)
        }
        return img
    }

    /* ---------------------------------------------------------------- capture callbacks */
    func captureOutput(_ output: AVCaptureOutput, didOutput sb: CMSampleBuffer, from connection: AVCaptureConnection) {
        if output is AVCaptureVideoDataOutput { videoFrame(sb) } else { audioFrame(sb) }
    }

    private func videoFrame(_ sb: CMSampleBuffer) {
        guard let pb = CMSampleBufferGetImageBuffer(sb) else { return }
        let src = CIImage(cvPixelBuffer: pb)
        lock.lock(); latest = src; lock.unlock()
        let pts = CMSampleBufferGetPresentationTimeStamp(sb)
        if recording, !paused, let w = writer, let vi = vIn, let ad = adaptor {
            if !started { w.startSession(atSourceTime: pts); recStartPts = pts; started = true }
            let t = CMTimeSubtract(pts, pauseTotal)
            if vi.isReadyForMoreMediaData, let pool = ad.pixelBufferPool {
                var out: CVPixelBuffer?
                CVPixelBufferPoolCreatePixelBuffer(nil, pool, &out)
                if let o = out {
                    ci.render(render(src, W: CGFloat(outW), H: CGFloat(outH)), to: o, bounds: CGRect(x: 0, y: 0, width: outW, height: outH), colorSpace: CGColorSpace(name: CGColorSpace.sRGB))
                    ad.append(o, withPresentationTime: t); lastPts = t
                }
            }
        }
        if paused, pauseStart == .invalid { pauseStart = pts }
        if !paused, pauseStart != .invalid { pauseTotal = CMTimeAdd(pauseTotal, CMTimeSubtract(pts, pauseStart)); pauseStart = .invalid }
        frames += 1
        let now = CACurrentMediaTime()
        if now - fpsT0 >= 1 {
            let f = Int((Double(frames) / (now - fpsT0)).rounded()); frames = 0; fpsT0 = now
            js("window.onCamStats && onCamStats({fps:\(f),camFps:\(camFps),w:\(outW),h:\(outH)})")
        }
        if snapReq { snapReq = false; doSnap(src) }
        lock.lock(); let busy = previewBusy; if !busy { previewBusy = true }; lock.unlock()
        if !busy { previewQ.async { self.drawPreview(src) } }
    }

    private func audioFrame(_ sb: CMSampleBuffer) {
        // meter
        var abl = AudioBufferList(); var blk: CMBlockBuffer?
        if CMSampleBufferGetAudioBufferListWithRetainedBlockBuffer(sb, bufferListSizeNeededOut: nil, bufferListOut: &abl, bufferListSize: MemoryLayout<AudioBufferList>.size, blockBufferAllocator: nil, blockBufferMemoryAllocator: nil, flags: 0, blockBufferOut: &blk) == noErr,
           let d = abl.mBuffers.mData {
            let n = Int(abl.mBuffers.mDataByteSize) / 2
            let p = d.bindMemory(to: Int16.self, capacity: n)
            for i in stride(from: 0, to: n, by: 4) { peak = max(peak, abs(Float(p[i]) / 32768)) }
        }
        let now = CACurrentMediaTime()
        if now - meterT > 0.07 { meterT = now; js("window.onMeter && onMeter(\(peak))"); peak = 0 }
        guard recording, started, !paused, let ai = aIn, ai.isReadyForMoreMediaData else { return }
        if CMTimeCompare(pauseTotal, .zero) == 0 { ai.append(sb); return }
        var count: CMItemCount = 0
        CMSampleBufferGetSampleTimingInfoArray(sb, entryCount: 0, arrayToFill: nil, entriesNeededOut: &count)
        var timing = [CMSampleTimingInfo](repeating: CMSampleTimingInfo(), count: count)
        CMSampleBufferGetSampleTimingInfoArray(sb, entryCount: count, arrayToFill: &timing, entriesNeededOut: &count)
        for i in 0..<timing.count { timing[i].presentationTimeStamp = CMTimeSubtract(timing[i].presentationTimeStamp, pauseTotal); timing[i].decodeTimeStamp = .invalid }
        var out: CMSampleBuffer?
        CMSampleBufferCreateCopyWithNewTiming(allocator: nil, sampleBuffer: sb, sampleTimingEntryCount: count, sampleTimingArray: &timing, sampleBufferOut: &out)
        if let o = out { ai.append(o) }
    }

    /* ---------------------------------------------------------------- preview */

    /// Renders the preview on its own queue (never on the main thread, so the UI stays responsive).
    private func drawPreview(_ s: CIImage) {
        defer { lock.lock(); previewBusy = false; lock.unlock() }
        let sz = preview.drawableSize
        guard sz.width > 0, sz.height > 0 else { return }
        guard let dr = metalLayer.nextDrawable(), let cb = queue.makeCommandBuffer() else {
            previewFails += 1
            if previewFails == 30 { js("console.log('preview: no drawable')") }
            return
        }
        previewFails = 0
        let W = CGFloat(dr.texture.width), H = CGFloat(dr.texture.height)
        let img = render(s, W: W, H: H)
        ci.render(img, to: dr.texture, commandBuffer: cb, bounds: CGRect(x: 0, y: 0, width: W, height: H), colorSpace: CGColorSpaceCreateDeviceRGB())
        cb.present(dr); cb.commit()
    }

    func snap() { snapReq = true }
    private func doSnap(_ src: CIImage) {
        let img = render(src, W: 160, H: 160, neutral: true)
        guard let cg = ci.createCGImage(img, from: CGRect(x: 0, y: 0, width: 160, height: 160)),
              let jpg = UIImage(cgImage: cg).jpegData(compressionQuality: 0.8) else { return }
        js("window.onCamSnap && onCamSnap('data:image/jpeg;base64,\(jpg.base64EncodedString())')")
    }

    /* ---------------------------------------------------------------- recording */
    func start() {
        Self.ensureRecDir()
        videoQ.async {
            let name = "rec_\(Int(Date().timeIntervalSince1970 * 1000))"
            let url = Self.recDir.appendingPathComponent(name + "_raw.mp4")
            try? FileManager.default.removeItem(at: url)
            guard let w = try? AVAssetWriter(outputURL: url, fileType: .mp4) else { return }
            let px = self.outW * self.outH
            let bitrate = min(80_000_000, px * self.camFps / 30 * 6)
            let vs: [String: Any] = [AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: self.outW, AVVideoHeightKey: self.outH,
                                     AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: bitrate, AVVideoExpectedSourceFrameRateKey: self.camFps,
                                                                       AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel]]
            let vi = AVAssetWriterInput(mediaType: .video, outputSettings: vs); vi.expectsMediaDataInRealTime = true
            let ad = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: vi, sourcePixelBufferAttributes: [
                kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA, kCVPixelBufferWidthKey as String: self.outW,
                kCVPixelBufferHeightKey as String: self.outH, kCVPixelBufferMetalCompatibilityKey as String: true])
            let asv: [String: Any] = [AVFormatIDKey: kAudioFormatMPEG4AAC, AVSampleRateKey: 48000, AVNumberOfChannelsKey: 1, AVEncoderBitRateKey: 128_000]
            let ai = AVAssetWriterInput(mediaType: .audio, outputSettings: asv); ai.expectsMediaDataInRealTime = true
            if w.canAdd(vi) { w.add(vi) }; if w.canAdd(ai) { w.add(ai) }
            guard w.startWriting() else { self.js("window.onRecDone && onRecDone({ok:false})"); return }
            self.writer = w; self.vIn = vi; self.aIn = ai; self.adaptor = ad; self.recURL = url
            self.started = false; self.paused = false; self.pauseTotal = .zero; self.pauseStart = .invalid
            self.sfxEvents = []
            self.recording = true
        }
    }

    func pause(_ on: Bool) { videoQ.async { if self.recording { self.paused = on } } }

    func addSfx(_ pcm: [Float]) {
        videoQ.async {
            guard self.recording, self.started else { return }
            let t = CMTimeGetSeconds(CMTimeSubtract(CMTimeSubtract(self.lastPts, .zero), CMTimeSubtract(self.recStartPts, .zero)))
            self.sfxEvents.append((max(0, t), pcm))
        }
    }

    func stop(report: Bool = true) {
        videoQ.async {
            guard self.recording, let w = self.writer else { return }
            self.recording = false
            self.vIn?.markAsFinished(); self.aIn?.markAsFinished()
            let raw = self.recURL!, sfx = self.sfxEvents
            w.finishWriting {
                self.writer = nil
                guard report else { return }
                guard w.status == .completed else { self.js("window.onRecDone && onRecDone({ok:false})"); return }
                // apply the selected voice effect + sound effects, keep the video track as is
                self.reFx(raw: raw, fx: self.fx, wet: self.wet, sfx: sfx, idx: 0) { out in
                    guard let o = out else { self.js("window.onRecDone && onRecDone({ok:false})"); return }
                    self.lastSfx[raw.lastPathComponent] = sfx
                    self.js("window.onRecDone && onRecDone({ok:true,url:'\(o.absoluteString)',name:'\(o.lastPathComponent)',w:\(self.outW),h:\(self.outH),fps:\(self.camFps)})")
                }
            }
        }
    }
    private var lastSfx: [String: [(Double, [Float])]] = [:]

    /// JS asks to change the voice effect on the finished video
    func reFxByName(_ name: String, fx: String, wet: Int, idx: Int) {
        let base = name.replacingOccurrences(of: #"(_fx\d+)?\.mp4$"#, with: "", options: .regularExpression)
        let raw = Self.recDir.appendingPathComponent(base.replacingOccurrences(of: "_raw", with: "") + "_raw.mp4")
        reFx(raw: raw, fx: fx, wet: wet, sfx: lastSfx[raw.lastPathComponent] ?? [], idx: idx) { out in
            if let o = out { self.js("window.onReFx && onReFx({ok:true,url:'\(o.absoluteString)',name:'\(o.lastPathComponent)'})") }
            else { self.js("window.onReFx && onReFx({ok:false})") }
        }
    }

    private func reFx(raw: URL, fx: String, wet: Int, sfx: [(Double, [Float])], idx: Int, done: @escaping (URL?) -> Void) {
        DispatchQueue.global(qos: .userInitiated).async {
            let asset = AVURLAsset(url: raw)
            guard let at = asset.tracks(withMediaType: .audio).first, let vt = asset.tracks(withMediaType: .video).first else { done(nil); return }
            // 1. decode the recorded audio to float PCM
            guard let reader = try? AVAssetReader(asset: asset) else { done(nil); return }
            let sr = 48000.0
            let ro = AVAssetReaderTrackOutput(track: at, outputSettings: [AVFormatIDKey: kAudioFormatLinearPCM, AVSampleRateKey: sr, AVNumberOfChannelsKey: 1,
                                                                          AVLinearPCMBitDepthKey: 32, AVLinearPCMIsFloatKey: true, AVLinearPCMIsNonInterleaved: false, AVLinearPCMIsBigEndianKey: false])
            reader.add(ro); reader.startReading()
            var samples = [Float]()
            while let sb = ro.copyNextSampleBuffer(), let bb = CMSampleBufferGetDataBuffer(sb) {
                var len = 0; var ptr: UnsafeMutablePointer<Int8>?
                CMBlockBufferGetDataPointer(bb, atOffset: 0, lengthAtOffsetOut: nil, totalLengthOut: &len, dataPointerOut: &ptr)
                if let p = ptr { p.withMemoryRebound(to: Float.self, capacity: len / 4) { samples.append(contentsOf: UnsafeBufferPointer(start: $0, count: len / 4)) } }
            }
            // mix sound effects into the voice track
            for (t, pcm) in sfx {
                let s0 = Int(t * sr)
                if s0 >= samples.count { continue }
                for i in 0..<pcm.count where s0 + i < samples.count { samples[s0 + i] += pcm[i] * 0.85 }
            }
            // 2. offline render through the effect chain
            let fmt = AVAudioFormat(standardFormatWithSampleRate: sr, channels: 1)!
            let outFmt = AVAudioFormat(standardFormatWithSampleRate: sr, channels: 2)!
            let eng = AVAudioEngine(); let player = AVAudioPlayerNode()
            eng.attach(player)
            var chain: [AVAudioNode] = []
            let w = Float(wet)
            switch fx {
            case "studio": let r = AVAudioUnitReverb(); r.loadFactoryPreset(.smallRoom); r.wetDryMix = min(100, w * 1.1); chain = [r]
            case "stage": let r = AVAudioUnitReverb(); r.loadFactoryPreset(.largeHall); r.wetDryMix = min(100, w * 1.2); chain = [r]
            case "echo": let d = AVAudioUnitDelay(); d.delayTime = 0.28; d.feedback = 35; d.lowPassCutoff = 4000; d.wetDryMix = min(100, w); chain = [d]
            case "radio":
                let eq = AVAudioUnitEQ(numberOfBands: 1); eq.bands[0].filterType = .bandPass; eq.bands[0].frequency = 1400; eq.bands[0].bandwidth = 1.5; eq.bands[0].bypass = false
                let ds = AVAudioUnitDistortion(); ds.loadFactoryPreset(.speechRadioTower); ds.wetDryMix = min(100, w)
                chain = [eq, ds]
            default: chain = []
            }
            chain.forEach { eng.attach($0) }
            var prev: AVAudioNode = player
            for n in chain { eng.connect(prev, to: n, format: fmt); prev = n }
            eng.connect(prev, to: eng.mainMixerNode, format: fmt)
            do { try eng.enableManualRenderingMode(.offline, format: outFmt, maximumFrameCount: 4096); try eng.start() } catch { done(nil); return }
            let inBuf = AVAudioPCMBuffer(pcmFormat: fmt, frameCapacity: AVAudioFrameCount(max(1, samples.count)))!
            inBuf.frameLength = AVAudioFrameCount(samples.count)
            samples.withUnsafeBufferPointer { src in inBuf.floatChannelData![0].update(from: src.baseAddress!, count: samples.count) }
            player.scheduleBuffer(inBuf, completionHandler: nil); player.play()
            let tail = fx == "stage" ? 2.5 : fx == "none" ? 0 : 1.2
            let total = AVAudioFramePosition(Double(samples.count) + tail * sr)
            let base = raw.deletingPathExtension().lastPathComponent.replacingOccurrences(of: "_raw", with: "")
            let audioURL = Self.recDir.appendingPathComponent(base + "_a\(idx).m4a")
            try? FileManager.default.removeItem(at: audioURL)
            guard let af = try? AVAudioFile(forWriting: audioURL, settings: [AVFormatIDKey: kAudioFormatMPEG4AAC, AVSampleRateKey: sr, AVNumberOfChannelsKey: 2, AVEncoderBitRateKey: 192_000]) else { done(nil); return }
            let ob = AVAudioPCMBuffer(pcmFormat: eng.manualRenderingFormat, frameCapacity: eng.manualRenderingMaximumFrameCount)!
            var lastP = -1
            while eng.manualRenderingSampleTime < total {
                let n = min(AVAudioFrameCount(total - eng.manualRenderingSampleTime), ob.frameCapacity)
                guard (try? eng.renderOffline(n, to: ob)) == .success else { break }
                // soft limiter
                for c in 0..<Int(ob.format.channelCount) { let p = ob.floatChannelData![c]; for i in 0..<Int(ob.frameLength) { p[i] = tanhf(p[i] * 1.1) / 1.1 * 1.0 } }
                try? af.write(from: ob)
                let pr = Int(Double(eng.manualRenderingSampleTime) / Double(total) * 80)
                if idx > 0, pr != lastP { lastP = pr; self.js("window.onReFx && onReFx({progress:\(pr)})") }
            }
            eng.stop()
            // 3. mux: original video track + new audio, no video re-encode
            let comp = AVMutableComposition()
            let dur = vt.timeRange.duration
            if let cv = comp.addMutableTrack(withMediaType: .video, preferredTrackID: kCMPersistentTrackID_Invalid) {
                try? cv.insertTimeRange(CMTimeRange(start: .zero, duration: dur), of: vt, at: .zero); cv.preferredTransform = vt.preferredTransform
            }
            let aa = AVURLAsset(url: audioURL)
            if let nat = aa.tracks(withMediaType: .audio).first, let ca = comp.addMutableTrack(withMediaType: .audio, preferredTrackID: kCMPersistentTrackID_Invalid) {
                try? ca.insertTimeRange(CMTimeRange(start: .zero, duration: min(dur, nat.timeRange.duration)), of: nat, at: .zero)
            }
            let out = Self.recDir.appendingPathComponent(base + (idx > 0 ? "_fx\(idx).mp4" : ".mp4"))
            try? FileManager.default.removeItem(at: out)
            guard let ex = AVAssetExportSession(asset: comp, presetName: AVAssetExportPresetPassthrough) else { done(nil); return }
            ex.outputURL = out; ex.outputFileType = .mp4
            ex.exportAsynchronously { done(ex.status == .completed ? out : nil) }
        }
    }

    /* ---------------------------------------------------------------- save / share */
    func save(name: String, share: Bool, from vc: UIViewController) -> String {
        let f = Self.recDir.appendingPathComponent((name as NSString).lastPathComponent)
        guard FileManager.default.fileExists(atPath: f.path) else { return "err:missing" }
        if share {
            DispatchQueue.main.async { vc.present(UIActivityViewController(activityItems: [f], applicationActivities: nil), animated: true) }
        } else {
            PHPhotoLibrary.requestAuthorization(for: .addOnly) { st in
                guard st == .authorized || st == .limited else { return }
                PHPhotoLibrary.shared().performChanges({ PHAssetChangeRequest.creationRequestForAssetFromVideo(atFileURL: f) }, completionHandler: nil)
            }
        }
        return "ok"
    }
}

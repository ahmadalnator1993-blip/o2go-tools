import UIKit
import AVFoundation
import CoreImage
import CoreImage.CIFilterBuiltins
import MetalKit
import Photos
import Vision

/// Native camera engine for iOS: AVCaptureSession (front camera, up to 60 fps / 4K) -> Core Image filters
/// -> Metal preview behind the transparent WKWebView + AVAssetWriter recording. Voice effects and sound effects
/// are applied after recording (offline AVAudioEngine render) and muxed back without re-encoding the video.
/// Face geometry in camera-buffer pixel coordinates (origin bottom-left, like CIImage).
struct FaceGeo {
    var eyeL = CGPoint.zero, eyeR = CGPoint.zero, mouth = CGPoint.zero, center = CGPoint.zero, jawL = CGPoint.zero, jawR = CGPoint.zero
    var eyeW: CGFloat = 0, mouthW: CGFloat = 0, mouthH: CGFloat = 0, faceW: CGFloat = 0, faceH: CGFloat = 0
    func mixed(_ o: FaceGeo, _ k: CGFloat) -> FaceGeo {
        func m(_ a: CGPoint, _ b: CGPoint) -> CGPoint { CGPoint(x: a.x + (b.x - a.x) * k, y: a.y + (b.y - a.y) * k) }
        func f(_ a: CGFloat, _ b: CGFloat) -> CGFloat { a + (b - a) * k }
        var r = FaceGeo()
        r.eyeL = m(eyeL, o.eyeL); r.eyeR = m(eyeR, o.eyeR); r.mouth = m(mouth, o.mouth); r.center = m(center, o.center)
        r.jawL = m(jawL, o.jawL); r.jawR = m(jawR, o.jawR)
        r.eyeW = f(eyeW, o.eyeW); r.mouthW = f(mouthW, o.mouthW); r.mouthH = f(mouthH, o.mouthH); r.faceW = f(faceW, o.faceW); r.faceH = f(faceH, o.faceH)
        return r
    }
}

/// Plain Metal-backed view we fully control (MTKView kept its own drawable and blocked ours).
/// face landmark outlines (image space) for makeup
struct FaceMk {
    var lo: [CGPoint] = [], li: [CGPoint] = [], el: [CGPoint] = [], er: [CGPoint] = [], bl: [CGPoint] = [], br: [CGPoint] = [], nc: [CGPoint] = []
    func mixed(_ o: FaceMk, _ k: CGFloat) -> FaceMk {
        func m(_ a: [CGPoint], _ b: [CGPoint]) -> [CGPoint] {
            guard a.count == b.count else { return b }
            return zip(a, b).map { CGPoint(x: $0.x + ($1.x - $0.x) * k, y: $0.y + ($1.y - $0.y) * k) }
        }
        return FaceMk(lo: m(lo, o.lo), li: m(li, o.li), el: m(el, o.el), er: m(er, o.er), bl: m(bl, o.bl), br: m(br, o.br), nc: m(nc, o.nc))
    }
}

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
    private lazy var ci = CIContext(mtlDevice: device, options: [.cacheIntermediates: false, .workingFormat: CIFormat.RGBA8, .highQualityDownsample: false])
    private var recTick = 0
    private let session = AVCaptureSession()
    private let videoQ = DispatchQueue(label: "tt.video")
    private let audioQ = DispatchQueue(label: "tt.audio")
    private let setupQ = DispatchQueue(label: "tt.setup", qos: .userInitiated)
    private let previewQ = DispatchQueue(label: "tt.preview", qos: .userInteractive)
    private var previewBusy = false
    // face tracking (Vision), ~10 times a second on its own queue
    private let faceQ = DispatchQueue(label: "tt.face", qos: .userInitiated)
    private var faceBusy = false, faceT = 0.0, faceSeenT = 0.0, faceMiss = 0, faceState = 0
    private var face: FaceGeo?
    private var faceMk: FaceMk?
    private var wantFace = false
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
        // 60 fps only up to 1080p: filtering + encoding 4K at 60 fps in real time is too heavy and makes recording stutter
        var fps = Double(wantFps >= 60 && longSide <= 1920 ? 60 : 30)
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
        let wf = ((o["face"] as? Bool) ?? false) || ((o["sm"] as? NSNumber)?.doubleValue ?? 0) > 0.01
        lock.lock(); P = o; wantFace = wf; lock.unlock()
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
    /// look: false gives the beauty frame only (what gets recorded, so the look can still be changed in the review screen)
    private func render(_ src: CIImage, W: CGFloat, H: CGFloat, neutral: Bool = false, look: Bool = true) -> CIImage {
        lock.lock(); let p = P; lock.unlock()
        var img = src
        let mirror = (p["mirror"] as? Bool) ?? true
        let rot = Int(num("rot", 0)) % 360
        var T = CGAffineTransform.identity
        func tf(_ t: CGAffineTransform) { img = img.transformed(by: t); T = T.concatenating(t) }
        if rot != 0 { tf(CGAffineTransform(rotationAngle: -CGFloat(rot) * .pi / 180)) }
        if mirror { tf(CGAffineTransform(scaleX: -1, y: 1)) }
        tf(CGAffineTransform(translationX: -img.extent.minX, y: -img.extent.minY))
        let zoom = neutral ? 1.7 : CGFloat(num("zoom", 1))
        let s = max(W / img.extent.width, H / img.extent.height) * zoom
        tf(CGAffineTransform(scaleX: s, y: s))
        let ox = (img.extent.width - W) / 2, oy = (img.extent.height - H) / 2
        tf(CGAffineTransform(translationX: -ox, y: -oy))
        let full = CGRect(x: 0, y: 0, width: W, height: H)
        img = img.cropped(to: full)
        if neutral { return img }

        // ---- face geometry in output space
        lock.lock(); let fgRaw = (CACurrentMediaTime() - faceSeenT < 1.5) ? face : nil; let fState = faceState; lock.unlock()
        var fg: FaceGeo?
        if let f = fgRaw {
            var g = FaceGeo()
            g.eyeL = f.eyeL.applying(T); g.eyeR = f.eyeR.applying(T); g.mouth = f.mouth.applying(T); g.center = f.center.applying(T)
            g.jawL = f.jawL.applying(T); g.jawR = f.jawR.applying(T)
            g.eyeW = f.eyeW * s; g.mouthW = f.mouthW * s; g.mouthH = f.mouthH * s; g.faceW = f.faceW * s; g.faceH = f.faceH * s
            fg = g
        }
        let faceOn = (p["face"] as? Bool) ?? false
        var ang: CGFloat = 0, down = CGPoint(x: 0, y: -1)
        if let g = fg {
            ang = atan2(g.eyeR.y - g.eyeL.y, g.eyeR.x - g.eyeL.x)
            let mid = CGPoint(x: (g.eyeL.x + g.eyeR.x) / 2, y: (g.eyeL.y + g.eyeR.y) / 2)
            let dx = g.mouth.x - mid.x, dy = g.mouth.y - mid.y, dl = max(1, hypot(dx, dy))
            down = CGPoint(x: dx / dl, y: dy / dl)
            // stable geometry derived from the eyes + mouth only (bounding box / contour points jitter)
            let d = max(8, hypot(g.eyeR.x - g.eyeL.x, g.eyeR.y - g.eyeL.y))
            var rt = CGPoint(x: (g.eyeR.x - g.eyeL.x) / d, y: (g.eyeR.y - g.eyeL.y) / d)
            if rt.x < 0 { rt = CGPoint(x: -rt.x, y: -rt.y) }
            // 'down' = perpendicular to the eye line (does not move when the mouth moves while talking)
            var pd = CGPoint(x: -rt.y, y: rt.x); if pd.x * dx + pd.y * dy < 0 { pd = CGPoint(x: -pd.x, y: -pd.y) }
            down = pd
            var gg = g
            gg.center = CGPoint(x: mid.x + down.x * d * 0.55, y: mid.y + down.y * d * 0.55)
            gg.faceW = d * 2.5; gg.faceH = d * 3.4
            gg.jawL = CGPoint(x: mid.x + down.x * d * 1.25 - rt.x * d * 0.95, y: mid.y + down.y * d * 1.25 - rt.y * d * 0.95)
            gg.jawR = CGPoint(x: mid.x + down.x * d * 1.25 + rt.x * d * 0.95, y: mid.y + down.y * d * 1.25 + rt.y * d * 0.95)
            fg = gg
        }
        func ellipse(_ c: CGPoint, _ rx: CGFloat, _ ry: CGFloat, _ v: CGFloat, hole: Bool = false) -> CIImage {
            let g = CIFilter.radialGradient(); g.center = .zero; g.radius0 = 0.62; g.radius1 = 1
            let w: CGFloat = hole ? 1 : 0
            g.color0 = CIColor(red: v, green: v, blue: v); g.color1 = CIColor(red: w, green: w, blue: w)
            let t = CGAffineTransform(scaleX: max(1, rx), y: max(1, ry)).concatenating(CGAffineTransform(rotationAngle: ang)).concatenating(CGAffineTransform(translationX: c.x, y: c.y))
            return (g.outputImage ?? CIImage.empty()).transformed(by: t).cropped(to: full)
        }
        func masked(_ fgImg: CIImage, over bg: CIImage, _ mask: CIImage) -> CIImage {
            let b = CIFilter.blendWithMask(); b.inputImage = fgImg; b.backgroundImage = bg; b.maskImage = mask
            return (b.outputImage ?? bg).cropped(to: full)
        }
        func bump(_ c: CGPoint, _ r: CGFloat, _ k: CGFloat) {
            let b = CIFilter.bumpDistortion(); b.inputImage = img.clampedToExtent(); b.center = c; b.radius = Float(r); b.scale = Float(k)
            img = (b.outputImage ?? img).cropped(to: full)
        }
        // ---- reshape: bigger eyes, wider jaw
        if faceOn, let g = fg {
            let ey = CGFloat(num("eyes", 0)), jw = CGFloat(num("jaw", 0))
            if ey > 0.005 { bump(g.eyeL, g.eyeW * 1.35, ey * 1.25); bump(g.eyeR, g.eyeW * 1.35, ey * 1.25) }
            if jw > 0.003 { bump(g.jawL, g.faceW * 0.32, jw * 2.2); bump(g.jawR, g.faceW * 0.32, jw * 2.2) }
        }

        let base = img
        let sm = num("sm", 0)
        if sm > 0.01, let g = fg {
            // foundation only on the face
            let q: CGFloat = 0.25
            let small = img.transformed(by: CGAffineTransform(scaleX: q, y: q))
            let blur = small.clampedToExtent().applyingGaussianBlur(sigma: Double(max(60, g.faceW) * q) / 55)
                .transformed(by: CGAffineTransform(scaleX: 1 / q, y: 1 / q)).cropped(to: full)
            let lift = CIFilter.colorControls(); lift.inputImage = blur; lift.brightness = 0.012; lift.contrast = 1; lift.saturation = 1
            var mask = ellipse(g.center, g.faceW * 0.5, g.faceH * 0.5, CGFloat(min(0.72, sm * 1.55)))
            // keep eyes, brows and lips sharp
            func cut(_ c: CGPoint, _ rx: CGFloat, _ ry: CGFloat) {
                let m = CIFilter.multiplyCompositing(); m.inputImage = ellipse(c, rx, ry, 0, hole: true); m.backgroundImage = mask
                mask = (m.outputImage ?? mask).cropped(to: full)
            }
            let up = g.eyeW * 0.28
            cut(CGPoint(x: g.eyeL.x - down.x * up, y: g.eyeL.y - down.y * up), g.eyeW * 1.15, g.eyeW * 0.95)
            cut(CGPoint(x: g.eyeR.x - down.x * up, y: g.eyeR.y - down.y * up), g.eyeW * 1.15, g.eyeW * 0.95)
            cut(g.mouth, g.faceW * 0.22, g.faceW * 0.12)
            img = masked(lift.outputImage ?? blur, over: img, mask)
        } else if sm > 0.01, fState < 0 {
            let q: CGFloat = 0.25
            let small = img.transformed(by: CGAffineTransform(scaleX: q, y: q))
            let blur = small.clampedToExtent().applyingGaussianBlur(sigma: Double(W * q) / 360 * 2.2)
                .transformed(by: CGAffineTransform(scaleX: 1 / q, y: 1 / q)).cropped(to: img.extent)
            let d = CIFilter.dissolveTransition(); d.inputImage = img; d.targetImage = blur; d.time = Float(min(0.85, sm * 1.3))
            img = d.outputImage ?? img
        }
        if faceOn, let g = fg {
            let un = CGFloat(num("under", 0)), te = CGFloat(num("teeth", 0))
            if un > 0.01 {
                let off = g.eyeW * 0.62
                let cl = CGPoint(x: g.eyeL.x + down.x * off, y: g.eyeL.y + down.y * off), cr = CGPoint(x: g.eyeR.x + down.x * off, y: g.eyeR.y + down.y * off)
                let mx = CIFilter.maximumCompositing(); mx.inputImage = ellipse(cl, g.eyeW * 0.72, g.eyeW * 0.36, min(0.95, un)); mx.backgroundImage = ellipse(cr, g.eyeW * 0.72, g.eyeW * 0.36, min(0.95, un))
                let br = CIFilter.colorMatrix(); br.inputImage = img.clampedToExtent().applyingGaussianBlur(sigma: Double(max(2, g.eyeW * 0.05))).cropped(to: full)
                br.biasVector = CIVector(x: 0.085, y: 0.07, z: 0.055, w: 0)
                img = masked(br.outputImage ?? img, over: img, mx.outputImage ?? CIImage.empty())
            }
            if te > 0.01, g.mouthH > g.mouthW * 0.07 {
                let wh = CIFilter.colorControls(); wh.inputImage = img; wh.saturation = 0.3; wh.brightness = 0.045; wh.contrast = 1.03
                img = masked(wh.outputImage ?? img, over: img, ellipse(g.mouth, g.mouthW * 0.56, max(g.mouthH * 0.62, 2), min(0.9, te)))
            }
        }
        _ = base
        if faceOn { img = drawMakeup(img, fg, T: T, full: full, p: p, down: down) }
        img = img.cropped(to: full)
        if !look { return img }
        lock.lock(); let lutProto = lutFilter; lock.unlock()
        return Self.applyLook(img, p: p, lut: lutProto, mark: mark, W: W, H: H)
    }

    /// Makeup like the Android version: masks drawn from the face landmarks at quarter size, blurred, then each colour blended in.
    /// mk = [lip, lipRGB, blush, blushRGB, shadow, shadowRGB, liner, brow, contour, highlight]
    private func drawMakeup(_ src: CIImage, _ fg: FaceGeo?, T: CGAffineTransform, full: CGRect, p: [String: Any], down: CGPoint) -> CIImage {
        guard let arr = p["mk"] as? [Any], arr.count >= 16, let g0 = fg else { return src }
        lock.lock(); let raw = (CACurrentMediaTime() - faceSeenT < 1.5) ? faceMk : nil; lock.unlock()
        guard let m = raw, m.lo.count > 3 else { return src }
        let v = arr.map { ($0 as? NSNumber)?.doubleValue ?? 0 }
        let W = full.width, H = full.height, q: CGFloat = 0.25
        let mw = max(8, Int(W * q)), mh = max(8, Int(H * q))
        func tp(_ a: [CGPoint]) -> [CGPoint] { a.map { let o = $0.applying(T); return CGPoint(x: o.x * q, y: o.y * q) } }
        func sp(_ c: CGPoint) -> CGPoint { CGPoint(x: c.x * q, y: c.y * q) }
        let lo = tp(m.lo), li = tp(m.li), el = tp(m.el), er = tp(m.er), bl = tp(m.bl), br = tp(m.br), nc = tp(m.nc)
        let eL = sp(g0.eyeL), eR = sp(g0.eyeR), mid = CGPoint(x: (eL.x + eR.x) / 2, y: (eL.y + eR.y) / 2)
        let d = max(4, hypot(eR.x - eL.x, eR.y - eL.y)), ew = g0.eyeW * q, fw = d * 2.5, fh = d * 3.4
        let dn = down, rt = CGPoint(x: -down.y, y: down.x)
        let fc = CGPoint(x: mid.x + dn.x * d * 0.55, y: mid.y + dn.y * d * 0.55)
        func add(_ a: CGPoint, _ b: CGPoint, _ k: CGFloat) -> CGPoint { CGPoint(x: a.x + b.x * k, y: a.y + b.y * k) }
        func dot(_ a: CGPoint, _ b: CGPoint) -> CGFloat { a.x * b.x + a.y * b.y }
        func sub(_ a: CGPoint, _ b: CGPoint) -> CGPoint { CGPoint(x: a.x - b.x, y: a.y - b.y) }
        func mean(_ a: [CGPoint]) -> CGPoint { guard !a.isEmpty else { return .zero }; var x: CGFloat = 0, y: CGFloat = 0; for p in a { x += p.x; y += p.y }; return CGPoint(x: x / CGFloat(a.count), y: y / CGFloat(a.count)) }
        let gray = CGColorSpaceCreateDeviceGray()
        func mask(blur: CGFloat, _ draw: (CGContext) -> Void) -> CIImage? {
            guard let c = CGContext(data: nil, width: mw, height: mh, bitsPerComponent: 8, bytesPerRow: 0, space: gray, bitmapInfo: CGImageAlphaInfo.none.rawValue) else { return nil }
            c.setFillColor(gray: 0, alpha: 1); c.fill(CGRect(x: 0, y: 0, width: mw, height: mh))
            c.setLineCap(.round); c.setLineJoin(.round)
            draw(c)
            guard let cg = c.makeImage() else { return nil }
            var im = CIImage(cgImage: cg, options: [.colorSpace: NSNull()])
            if blur > 0.3 { im = im.clampedToExtent().applyingGaussianBlur(sigma: Double(blur)).cropped(to: im.extent) }
            return im.transformed(by: CGAffineTransform(scaleX: W / CGFloat(mw), y: H / CGFloat(mh))).cropped(to: full)
        }
        func glow(_ c: CGContext, _ ctr: CGPoint, _ r: CGFloat, _ val: CGFloat) {
            guard let gr = CGGradient(colorSpace: gray, colorComponents: [val, 1, val * 0.5, 1, 0, 1], locations: [0, 0.55, 1], count: 3) else { return }
            c.setBlendMode(.lighten); c.drawRadialGradient(gr, startCenter: ctr, startRadius: 0, endCenter: ctr, endRadius: max(1, r), options: []); c.setBlendMode(.normal)
        }
        var img = src
        func blend(_ layer: CIImage?, _ mk: CIImage?) {
            guard let l = layer, let k = mk else { return }
            let b = CIFilter.blendWithMask(); b.inputImage = l.cropped(to: full); b.backgroundImage = img; b.maskImage = k
            img = (b.outputImage ?? img).cropped(to: full)
        }
        /// colour scaled by the picture's brightness: c*(k0 + k1*Y)
        func lumTint(_ r: Double, _ g: Double, _ b: Double, _ k0: Double, _ k1: Double) -> CIImage? {
            let f = CIFilter.colorMatrix(); f.inputImage = src
            func row(_ c: Double) -> CIVector { CIVector(x: CGFloat(c * k1 * 0.299), y: CGFloat(c * k1 * 0.587), z: CGFloat(c * k1 * 0.114), w: 0) }
            f.rVector = row(r); f.gVector = row(g); f.bVector = row(b); f.aVector = CIVector(x: 0, y: 0, z: 0, w: 1)
            f.biasVector = CIVector(x: CGFloat(r * k0), y: CGFloat(g * k0), z: CGFloat(b * k0), w: 0)
            return f.outputImage
        }
        func scaled(_ kr: Double, _ kg: Double, _ kb: Double, bias: (Double, Double, Double) = (0, 0, 0)) -> CIImage? {
            let f = CIFilter.colorMatrix(); f.inputImage = src
            f.rVector = CIVector(x: CGFloat(kr), y: 0, z: 0, w: 0); f.gVector = CIVector(x: 0, y: CGFloat(kg), z: 0, w: 0); f.bVector = CIVector(x: 0, y: 0, z: CGFloat(kb), w: 0)
            f.aVector = CIVector(x: 0, y: 0, z: 0, w: 1); f.biasVector = CIVector(x: CGFloat(bias.0), y: CGFloat(bias.1), z: CGFloat(bias.2), w: 0)
            return f.outputImage
        }
        // upper lids (points above the eye centre, ordered across the face) and the outer corner side
        func lid(_ e: [CGPoint]) -> (pts: [CGPoint], c: CGPoint, w: CGFloat, side: CGFloat)? {
            guard e.count >= 4 else { return nil }
            let c = mean(e)
            let lo = e.min { dot($0, rt) < dot($1, rt) }!, hi = e.max { dot($0, rt) < dot($1, rt) }!
            var up = e.filter { $0 == lo || $0 == hi || dot(sub($0, c), dn) < 0 }
            up.sort { dot($0, rt) < dot($1, rt) }
            return (up, c, dot(sub(hi, lo), rt), dot(sub(c, fc), rt) >= 0 ? 1 : -1)
        }
        let lids = [(lid(el), bl), (lid(er), br)]
        // lips
        if v[0] > 0.01 {
            blend(lumTint(v[1], v[2], v[3], 0.42, 0.85), mask(blur: max(0.6, ew * 0.06)) { c in
                let path = CGMutablePath(); path.addLines(between: lo); path.closeSubpath()
                if li.count > 2 { path.addLines(between: li); path.closeSubpath() }
                c.addPath(path); c.setFillColor(gray: CGFloat(min(1, v[0] * 0.85)), alpha: 1); c.fillPath(using: .evenOdd)
            })
        }
        // blush
        if v[4] > 0.01 {
            let k = { (c: Double) in 1 + (c * 1.25 - 1) * 0.85 }
            blend(scaled(k(v[5]), k(v[6]), k(v[7]), bias: (v[5] * 0.04, v[6] * 0.04, v[7] * 0.04)), mask(blur: 0) { c in
                for e in [eL, eR] {
                    let side: CGFloat = dot(sub(e, mid), rt) >= 0 ? 1 : -1
                    glow(c, add(add(e, dn, d * 0.85), rt, side * d * 0.12), d * 0.45, CGFloat(min(1, v[4] * 0.55)))
                }
            })
        }
        // eye shadow
        if v[8] > 0.01 {
            blend(lumTint(v[9], v[10], v[11], 0.35, 0.75), mask(blur: max(0.8, ew * 0.11)) { c in
                for (lz, brow) in lids {
                    guard let l = lz, l.pts.count > 1 else { continue }
                    let h = max(l.w * 0.25, brow.isEmpty ? l.w * 0.5 : dot(sub(l.c, mean(brow)), dn) * 0.9)
                    let path = CGMutablePath(); path.addLines(between: l.pts)
                    let n = l.pts.count
                    for i in stride(from: n - 1, through: 0, by: -1) {
                        let t = CGFloat(i) / CGFloat(max(1, n - 1)), arch = 0.62 + 0.25 * sin(.pi * t)
                        path.addLine(to: add(l.pts[i], dn, -h * arch))
                    }
                    path.closeSubpath(); c.addPath(path)
                }
                c.setFillColor(gray: CGFloat(min(1, v[8] * 0.7)), alpha: 1); c.fillPath()
            })
        }
        // eyeliner with a small wing
        if v[12] > 0.01 {
            blend(CIImage(color: CIColor(red: 0.04, green: 0.03, blue: 0.04)), mask(blur: 0.5) { c in
                for (lz, _) in lids {
                    guard let l = lz, l.pts.count > 1 else { continue }
                    var line = l.pts.map { add($0, dn, -l.w * 0.012) }
                    let outer = l.side > 0 ? line.last! : line.first!
                    let wing = add(add(outer, rt, l.side * l.w * 0.2), dn, -l.w * 0.1)
                    if l.side > 0 { line.append(wing) } else { line.insert(wing, at: 0) }
                    c.addLines(between: line)
                    c.setLineWidth(max(1, l.w * 0.065)); c.setStrokeColor(gray: CGFloat(min(1, v[12] * 0.9)), alpha: 1); c.strokePath()
                }
            })
        }
        // brows
        if v[13] > 0.01 {
            blend(scaled(0.42, 0.42, 0.42), mask(blur: max(0.5, ew * 0.04)) { c in
                for b in [bl, br] where b.count > 2 {
                    let path = CGMutablePath(); path.addLines(between: b); path.closeSubpath()
                    c.addPath(path); c.setFillColor(gray: CGFloat(min(1, v[13] * 0.75)), alpha: 1); c.fillPath()
                    c.addLines(between: b); c.setLineWidth(max(1, ew * 0.12)); c.setStrokeColor(gray: CGFloat(min(1, v[13] * 0.75)), alpha: 1); c.strokePath()
                }
            })
        }
        // contour: under the cheekbones and the sides of the nose
        if v[14] > 0.01 {
            blend(scaled(0.6, 0.6, 0.6), mask(blur: max(1, fw * 0.045)) { c in
                for sg in [CGFloat(-1), 1] {
                    let a = add(add(fc, rt, sg * fw * 0.47), dn, fh * 0.02), b = add(add(fc, rt, sg * fw * 0.25), dn, fh * 0.2)
                    c.move(to: a); c.addLine(to: b); c.setLineWidth(fw * 0.055); c.setStrokeColor(gray: CGFloat(min(1, v[14] * 0.63)), alpha: 1); c.strokePath()
                    if nc.count >= 2, let n0 = nc.first, let n1 = nc.last {
                        let x0 = add(add(n0, sub(n1, n0), 0.2), rt, sg * fw * 0.055), x1 = add(add(n0, sub(n1, n0), 0.85), rt, sg * fw * 0.063)
                        c.move(to: x0); c.addLine(to: x1); c.setLineWidth(fw * 0.016); c.setStrokeColor(gray: CGFloat(min(1, v[14] * 0.47)), alpha: 1); c.strokePath()
                    }
                }
            })
        }
        // highlight: nose bridge, cheekbones, cupid's bow, chin, forehead
        if v[15] > 0.01 {
            let a = CGFloat(v[15])
            blend(scaled(1, 1, 1, bias: (0.22, 0.213, 0.2)), mask(blur: max(1, fw * 0.018)) { c in
                if nc.count >= 2, let n0 = nc.first, let n1 = nc.last {
                    c.move(to: add(n0, sub(n1, n0), 0.1)); c.addLine(to: add(n0, sub(n1, n0), 0.8))
                    c.setLineWidth(fw * 0.018); c.setStrokeColor(gray: min(1, a * 0.82), alpha: 1); c.strokePath()
                }
                for e in [eL, eR] {
                    let side: CGFloat = dot(sub(e, mid), rt) >= 0 ? 1 : -1
                    glow(c, add(add(e, dn, d * 0.55), rt, side * d * 0.22), fw * 0.09, min(1, a * 0.69))
                }
                let top = lo.max { dot($0, dn) > dot($1, dn) } ?? sp(g0.mouth)
                glow(c, add(top, dn, -fh * 0.012), fw * 0.03, min(1, a * 0.78))
                glow(c, add(sp(g0.mouth), dn, d * 0.75), fw * 0.06, min(1, a * 0.44))
                glow(c, add(mid, dn, -d * 0.85), fw * 0.13, min(1, a * 0.44))
            })
        }
        return img
    }

    /// The colour look (LUT, brightness, contrast, colour, warmth, sharpening, vignette, strength, watermark) on any W x H picture:
    /// the camera preview, and the recorded take in the review screen and the export.
    static func applyLook(_ src: CIImage, p: [String: Any], lut: CIFilter?, mark: CIImage, W: CGFloat, H: CGFloat) -> CIImage {
        func n(_ k: String, _ d: Double) -> Double { (p[k] as? NSNumber)?.doubleValue ?? d }
        var img = src
        if let lf = lut?.copy() as? CIFilter { lf.setValue(img, forKey: kCIInputImageKey); img = lf.outputImage ?? img }
        let cc = CIFilter.colorControls(); cc.inputImage = img
        cc.brightness = Float(n("bri", 1) - 1) * 0.5; cc.contrast = Float(n("con", 1)); cc.saturation = Float(n("sat", 1))
        img = cc.outputImage ?? img
        let warm = n("warm", 0)
        if abs(warm) > 0.005 {
            let t = CIFilter.temperatureAndTint(); t.inputImage = img
            t.neutral = CIVector(x: 6500, y: 0); t.targetNeutral = CIVector(x: CGFloat(6500 + warm * 4000), y: 0)
            img = t.outputImage ?? img
        }
        let sharp = n("sharp", 0)
        if sharp > 0 { let f = CIFilter.sharpenLuminance(); f.inputImage = img; f.sharpness = Float(sharp * 0.8); img = f.outputImage ?? img }
        let vig = n("vig", 0)
        if vig > 0 { let v = CIFilter.vignette(); v.inputImage = img; v.intensity = Float(vig * 1.6); v.radius = Float(min(W, H) / 120); img = v.outputImage ?? img }
        let inten = n("int", 1)
        if inten < 0.99 { let d = CIFilter.dissolveTransition(); d.inputImage = src; d.targetImage = img; d.time = Float(inten); img = d.outputImage ?? img }
        img = img.cropped(to: CGRect(x: 0, y: 0, width: W, height: H))
        if (p["mark"] as? Bool) ?? true {
            let mw = W * 0.30, sc = mw / mark.extent.width
            let m = mark.transformed(by: CGAffineTransform(scaleX: sc, y: sc)).transformed(by: CGAffineTransform(translationX: W * 0.04, y: H * 0.045))
            img = m.composited(over: img)
        }
        return img
    }

    /// true when the look changes nothing (the take can be kept without re-encoding)
    static func lookIsIdentity(_ p: [String: Any]) -> Bool {
        func n(_ k: String, _ d: Double) -> Double { (p[k] as? NSNumber)?.doubleValue ?? d }
        return ((p["lut"] as? String) ?? "").isEmpty && n("bri", 1) == 1 && n("con", 1) == 1 && n("sat", 1) == 1 && n("warm", 0) == 0
            && n("sharp", 0) == 0 && n("vig", 0) == 0 && !((p["mark"] as? Bool) ?? false)
    }

    /* ---------------------------------------------------------------- capture callbacks */
    func captureOutput(_ output: AVCaptureOutput, didOutput sb: CMSampleBuffer, from connection: AVCaptureConnection) {
        if output is AVCaptureVideoDataOutput { videoFrame(sb) } else { audioFrame(sb) }
    }

    private func videoFrame(_ sb: CMSampleBuffer) {
        guard let pb = CMSampleBufferGetImageBuffer(sb) else { return }
        let src = CIImage(cvPixelBuffer: pb)
        var recorded: CVPixelBuffer?
        let tNow = CACurrentMediaTime()
        lock.lock(); latest = src
        let runFace = wantFace && !faceBusy && tNow - faceT > 0.09
        if runFace { faceBusy = true; faceT = tNow }
        lock.unlock()
        if runFace { faceQ.async { self.detectFace(pb) } }
        let pts = CMSampleBufferGetPresentationTimeStamp(sb)
        if recording, !paused, let w = writer, let vi = vIn, let ad = adaptor {
            if !started { w.startSession(atSourceTime: pts); recStartPts = pts; started = true }
            let t = CMTimeSubtract(pts, pauseTotal)
            if vi.isReadyForMoreMediaData, let pool = ad.pixelBufferPool {
                var out: CVPixelBuffer?
                CVPixelBufferPoolCreatePixelBuffer(nil, pool, &out)
                if let o = out {
                    ci.render(render(src, W: CGFloat(outW), H: CGFloat(outH), look: false), to: o, bounds: CGRect(x: 0, y: 0, width: outW, height: outH), colorSpace: CGColorSpace(name: CGColorSpace.sRGB))
                    ad.append(o, withPresentationTime: t); lastPts = t
                    recorded = o        // the preview shows this finished frame instead of filtering the camera frame a second time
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
        if !busy {
            recTick += 1
            // while recording at 60 fps the screen preview only needs every second frame
            if recording, camFps >= 60, recTick % 2 == 1 { lock.lock(); previewBusy = false; lock.unlock() }
            else { let rec = recorded; previewQ.async { self.drawPreview(src, done: rec) } }
        }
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

    /* ---------------------------------------------------------------- face tracking */
    private func setFaceState(_ v: Int) {
        lock.lock(); let ch = faceState != v; faceState = v; lock.unlock()
        if ch { js("window.onFace && onFace(\(v))") }
    }
    private func detectFace(_ pb: CVPixelBuffer) {
        defer { lock.lock(); faceBusy = false; lock.unlock() }
        let req = VNDetectFaceLandmarksRequest()
        do { try VNImageRequestHandler(cvPixelBuffer: pb, orientation: .up, options: [:]).perform([req]) }
        catch { setFaceState(-1); return }
        let W = CGFloat(CVPixelBufferGetWidth(pb)), H = CGFloat(CVPixelBufferGetHeight(pb))
        let best = (req.results ?? []).max { $0.boundingBox.width * $0.boundingBox.height < $1.boundingBox.width * $1.boundingBox.height }
        guard let f = best, let lm = f.landmarks else {
            lock.lock(); faceMiss += 1; let m = faceMiss; lock.unlock()
            if m >= 6 { setFaceState(0) }
            return
        }
        let size = CGSize(width: W, height: H)
        func pts(_ r: VNFaceLandmarkRegion2D?) -> [CGPoint] { r?.pointsInImage(imageSize: size) ?? [] }
        func box(_ a: [CGPoint]) -> CGRect {
            guard let p0 = a.first else { return .zero }
            var x0 = p0.x, x1 = p0.x, y0 = p0.y, y1 = p0.y
            for q in a { x0 = min(x0, q.x); x1 = max(x1, q.x); y0 = min(y0, q.y); y1 = max(y1, q.y) }
            return CGRect(x: x0, y: y0, width: x1 - x0, height: y1 - y0)
        }
        let le = box(pts(lm.leftEye)), re = box(pts(lm.rightEye))
        guard le.width > 1, re.width > 1 else { return }
        let bb = CGRect(x: f.boundingBox.minX * W, y: f.boundingBox.minY * H, width: f.boundingBox.width * W, height: f.boundingBox.height * H)
        var g = FaceGeo()
        g.eyeL = CGPoint(x: le.midX, y: le.midY); g.eyeR = CGPoint(x: re.midX, y: re.midY)
        g.eyeW = max(max(le.width, le.height), max(re.width, re.height))
        let inner = pts(lm.innerLips), outer = pts(lm.outerLips)
        let ib = box(inner.isEmpty ? outer : inner), ob = box(outer.isEmpty ? inner : outer)
        g.mouth = ob.width > 0 ? CGPoint(x: ob.midX, y: ob.midY) : CGPoint(x: bb.midX, y: bb.minY + bb.height * 0.25)
        g.mouthW = max(ib.width, ib.height); g.mouthH = min(ib.width, ib.height)
        g.center = CGPoint(x: bb.midX, y: bb.midY); g.faceW = bb.width; g.faceH = bb.height
        let contour = pts(lm.faceContour)
        if contour.count >= 6 {
            g.jawL = contour[Int(Double(contour.count - 1) * 0.22)]; g.jawR = contour[Int(Double(contour.count - 1) * 0.78)]
        } else {
            g.jawL = CGPoint(x: bb.minX + bb.width * 0.12, y: bb.minY + bb.height * 0.22); g.jawR = CGPoint(x: bb.maxX - bb.width * 0.12, y: bb.minY + bb.height * 0.22)
        }
        let mkNow = FaceMk(lo: pts(lm.outerLips), li: pts(lm.innerLips), el: pts(lm.leftEye), er: pts(lm.rightEye),
                           bl: pts(lm.leftEyebrow), br: pts(lm.rightEyebrow), nc: pts(lm.noseCrest))
        lock.lock()
        faceMk = faceMk.map { $0.mixed(mkNow, 0.5) } ?? mkNow
        face = face.map { $0.mixed(g, 0.4) } ?? g
        faceSeenT = CACurrentMediaTime(); faceMiss = 0
        lock.unlock()
        setFaceState(1)
    }

    /* ---------------------------------------------------------------- preview */

    /// Renders the preview on its own queue (never on the main thread, so the UI stays responsive).
    private func drawPreview(_ s: CIImage, done: CVPixelBuffer? = nil) {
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
        let img: CIImage
        if let d = done {
            let f = CIImage(cvPixelBuffer: d)
            let k = max(W / f.extent.width, H / f.extent.height)
            let sc = f.transformed(by: CGAffineTransform(scaleX: k, y: k))
            let fit = sc.transformed(by: CGAffineTransform(translationX: -(sc.extent.width - W) / 2, y: -(sc.extent.height - H) / 2)).cropped(to: CGRect(x: 0, y: 0, width: W, height: H))
            lock.lock(); let p = P, lf = lutFilter; lock.unlock()
            img = Self.applyLook(fit, p: p, lut: lf, mark: mark, W: W, H: H)
        } else { img = render(s, W: W, H: H) }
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

    /// clean voice of a take (raw mic + sound effects), as 48 kHz mono float
    func cleanSamples(base: String) -> [Float]? {
        let raw = Self.recDir.appendingPathComponent(base + "_raw.mp4")
        let asset = AVURLAsset(url: raw)
        guard let at = asset.tracks(withMediaType: .audio).first, let reader = try? AVAssetReader(asset: asset) else { return nil }
        let ro = AVAssetReaderTrackOutput(track: at, outputSettings: [AVFormatIDKey: kAudioFormatLinearPCM, AVSampleRateKey: 48000.0, AVNumberOfChannelsKey: 1,
                                                                      AVLinearPCMBitDepthKey: 32, AVLinearPCMIsFloatKey: true, AVLinearPCMIsNonInterleaved: false, AVLinearPCMIsBigEndianKey: false])
        reader.add(ro); reader.startReading()
        var samples = [Float]()
        while let sb = ro.copyNextSampleBuffer(), let bb = CMSampleBufferGetDataBuffer(sb) {
            var len = 0; var ptr: UnsafeMutablePointer<Int8>?
            CMBlockBufferGetDataPointer(bb, atOffset: 0, lengthAtOffsetOut: nil, totalLengthOut: &len, dataPointerOut: &ptr)
            if let p = ptr { p.withMemoryRebound(to: Float.self, capacity: len / 4) { samples.append(contentsOf: UnsafeBufferPointer(start: $0, count: len / 4)) } }
        }
        for (t, pcm) in lastSfx[raw.lastPathComponent] ?? [] {
            let s0 = Int(t * 48000); if s0 >= samples.count { continue }
            for i in 0..<pcm.count where s0 + i < samples.count { samples[s0 + i] += pcm[i] * 0.85 }
        }
        return samples
    }

    /// review export, step 1: the take with the new voice effect (video kept as recorded)
    func reFxBase(_ base: String, fx: String, wet: Int, idx: Int, done: @escaping (URL?) -> Void) {
        let raw = Self.recDir.appendingPathComponent(base + "_raw.mp4")
        reFx(raw: raw, fx: fx, wet: wet, sfx: lastSfx[raw.lastPathComponent] ?? [], idx: idx, report: false, done: done)
    }

    private func reFx(raw: URL, fx: String, wet: Int, sfx: [(Double, [Float])], idx: Int, report: Bool = true, done: @escaping (URL?) -> Void) {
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
                if idx > 0, report, pr != lastP { lastP = pr; self.js("window.onReFx && onReFx({progress:\(pr)})") }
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
    /// done runs once the share sheet is closed or the video is in Photos (that is when a full-screen ad may follow)
    func save(name: String, share: Bool, from vc: UIViewController, done: (() -> Void)? = nil) -> String {
        let f = Self.recDir.appendingPathComponent((name as NSString).lastPathComponent)
        guard FileManager.default.fileExists(atPath: f.path) else { return "err:missing" }
        if share {
            DispatchQueue.main.async {
                let a = UIActivityViewController(activityItems: [f], applicationActivities: nil)
                a.completionWithItemsHandler = { _, _, _, _ in DispatchQueue.main.async { done?() } }
                vc.present(a, animated: true)
            }
        } else {
            PHPhotoLibrary.requestAuthorization(for: .addOnly) { st in
                guard st == .authorized || st == .limited else { DispatchQueue.main.async { done?() }; return }
                PHPhotoLibrary.shared().performChanges({ PHAssetChangeRequest.creationRequestForAssetFromVideo(atFileURL: f) }) { _, _ in
                    DispatchQueue.main.async { done?() }
                }
            }
        }
        return "ok"
    }
}

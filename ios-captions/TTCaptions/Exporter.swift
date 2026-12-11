import Foundation
import AVFoundation
import CoreImage
import UIKit

/// Burns the captions into the video. The caption frames are drawn by the page itself (the same canvas code as the
/// live preview, so the look matches exactly) and sent here as transparent PNG keyframes: (time, image).
/// Pipeline: AVAssetReader (BGRA frames, orientation applied) -> Core Image (video + overlay) -> AVAssetWriter H.264;
/// the audio track is copied as is.
final class Exporter {
    typealias Progress = (Int) -> Void

    private let input: URL, output: URL
    private let W: Int, H: Int
    private let keys: [(t: Double, img: CIImage)]
    private let ci = CIContext(options: [.cacheIntermediates: false])

    init(input: URL, output: URL, width: Int, height: Int, keys: [(Double, Data)]) {
        self.input = input; self.output = output; W = width; H = height
        var k: [(t: Double, img: CIImage)] = []
        for (t, d) in keys.sorted(by: { $0.0 < $1.0 }) {
            if let im = CIImage(data: d) { k.append((t, im)) }
        }
        self.keys = k
    }

    private func overlay(at t: Double) -> CIImage? {
        var best: CIImage?
        for k in keys { if k.t <= t + 0.0005 { best = k.img } else { break } }
        return best
    }

    static func orientation(_ t: CGAffineTransform) -> CGImagePropertyOrientation {
        let a = atan2(t.b, t.a) * 180 / .pi
        switch Int(a.rounded()) {
        case 90: return .right
        case -90, 270: return .left
        case 180, -180: return .down
        default: return .up
        }
    }

    func run(progress: @escaping Progress) throws {
        let asset = AVURLAsset(url: input)
        guard let vt = asset.tracks(withMediaType: .video).first else { throw Whisper.err("no video track") }
        let at = asset.tracks(withMediaType: .audio).first
        let dur = max(0.1, CMTimeGetSeconds(asset.duration))
        let orient = Self.orientation(vt.preferredTransform)
        let fps = vt.nominalFrameRate > 0 ? vt.nominalFrameRate : 30

        Whisper.removeFile(output)
        let reader = try AVAssetReader(asset: asset)
        let vOut = AVAssetReaderTrackOutput(track: vt, outputSettings: [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA])
        vOut.alwaysCopiesSampleData = false
        reader.add(vOut)
        var aOut: AVAssetReaderTrackOutput?
        if let a = at {
            let o = AVAssetReaderTrackOutput(track: a, outputSettings: nil)
            o.alwaysCopiesSampleData = false
            if reader.canAdd(o) { reader.add(o); aOut = o }
        }

        let writer = try AVAssetWriter(outputURL: output, fileType: .mp4)
        let bitrate = max(4_000_000, W * H * 6)
        let vIn = AVAssetWriterInput(mediaType: .video, outputSettings: [
            AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: W, AVVideoHeightKey: H,
            AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: bitrate, AVVideoExpectedSourceFrameRateKey: Int(fps.rounded()),
                                              AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel]])
        vIn.expectsMediaDataInRealTime = false
        let adaptor = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: vIn, sourcePixelBufferAttributes: [
            kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA,
            kCVPixelBufferWidthKey as String: W, kCVPixelBufferHeightKey as String: H])
        writer.add(vIn)
        var aIn: AVAssetWriterInput?
        if let a = at, aOut != nil {
            let hint = a.formatDescriptions.first.map { $0 as! CMFormatDescription }
            let i = AVAssetWriterInput(mediaType: .audio, outputSettings: nil, sourceFormatHint: hint)
            i.expectsMediaDataInRealTime = false
            if writer.canAdd(i) { writer.add(i); aIn = i }
        }

        guard reader.startReading() else { throw reader.error ?? Whisper.err("couldn't read the video") }
        guard writer.startWriting() else { throw writer.error ?? Whisper.err("couldn't write the video") }
        writer.startSession(atSourceTime: .zero)

        let group = DispatchGroup()
        let cs = CGColorSpace(name: CGColorSpace.sRGB)!
        var lastPct = -1
        var failure: Error?

        group.enter()
        let vq = DispatchQueue(label: "tt.export.v")
        vIn.requestMediaDataWhenReady(on: vq) { [self] in
            while vIn.isReadyForMoreMediaData {
                guard let sb = vOut.copyNextSampleBuffer() else { vIn.markAsFinished(); group.leave(); return }
                guard let pb = CMSampleBufferGetImageBuffer(sb) else { continue }
                let pts = CMSampleBufferGetPresentationTimeStamp(sb)
                var img = CIImage(cvPixelBuffer: pb).oriented(orient)
                img = img.transformed(by: CGAffineTransform(translationX: -img.extent.minX, y: -img.extent.minY))
                let sx = CGFloat(W) / img.extent.width, sy = CGFloat(H) / img.extent.height
                img = img.transformed(by: CGAffineTransform(scaleX: sx, y: sy))
                if let ov = overlay(at: CMTimeGetSeconds(pts)) {
                    let o = ov.transformed(by: CGAffineTransform(scaleX: CGFloat(W) / ov.extent.width, y: CGFloat(H) / ov.extent.height))
                    img = o.composited(over: img)
                }
                var out: CVPixelBuffer?
                if let pool = adaptor.pixelBufferPool { CVPixelBufferPoolCreatePixelBuffer(nil, pool, &out) }
                guard let o = out else { continue }
                ci.render(img.cropped(to: CGRect(x: 0, y: 0, width: W, height: H)), to: o, bounds: CGRect(x: 0, y: 0, width: W, height: H), colorSpace: cs)
                if !adaptor.append(o, withPresentationTime: pts) {
                    failure = writer.error ?? Whisper.err("write failed")
                    vIn.markAsFinished(); group.leave(); return
                }
                let pct = min(99, Int(CMTimeGetSeconds(pts) / dur * 99))
                if pct != lastPct { lastPct = pct; progress(pct) }
            }
        }

        if let ai = aIn, let ao = aOut {
            group.enter()
            let aq = DispatchQueue(label: "tt.export.a")
            ai.requestMediaDataWhenReady(on: aq) {
                while ai.isReadyForMoreMediaData {
                    guard let sb = ao.copyNextSampleBuffer() else { ai.markAsFinished(); group.leave(); return }
                    if !ai.append(sb) { ai.markAsFinished(); group.leave(); return }
                }
            }
        }

        group.wait()
        if let f = failure { reader.cancelReading(); writer.cancelWriting(); throw f }
        if reader.status == .failed { writer.cancelWriting(); throw reader.error ?? Whisper.err("read failed") }
        let sem = DispatchSemaphore(value: 0)
        writer.finishWriting { sem.signal() }
        sem.wait()
        if writer.status != .completed { throw writer.error ?? Whisper.err("export failed") }
        progress(100)
    }
}

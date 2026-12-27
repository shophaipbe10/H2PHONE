import Foundation
import CoreImage
import CoreMedia
import VideoToolbox
import ImageIO

final class H264Encoder {
    let queue = DispatchQueue(label: "h2.video.encoder", qos: .userInitiated)
    private let server: VideoServer
    private let context = CIContext(options: [.cacheIntermediates: false])
    private var session: VTCompressionSession?
    private var pool: CVPixelBufferPool?
    private var size = CGSize.zero
    private var rotation: UInt8 = 0
    private var lastInput: CMTime = .invalid
    private var lastPixels: CVPixelBuffer?
    private var forceKey = true
    init(server: VideoServer) { self.server = server }

    func submit(_ sample: CMSampleBuffer, orientation: CGImagePropertyOrientation) {
        autoreleasepool {
            guard let pixels = CMSampleBufferGetImageBuffer(sample) else { return }
            let pts = CMSampleBufferGetPresentationTimeStamp(sample)
            if lastInput.isValid && CMTimeGetSeconds(CMTimeSubtract(pts, lastInput)) < 1.0 / 30.0 { return }
            guard server.reserve() else { return }
            do {
                let image = CIImage(cvPixelBuffer: pixels).oriented(orientation)
                let extent = image.extent
                let factor = min(1.0, 1280.0 / max(extent.width, extent.height))
                let width = max(2, Int(extent.width * factor) / 2 * 2)
                let height = max(2, Int(extent.height * factor) / 2 * 2)
                let nextRotation: UInt8
                switch orientation { case .right: nextRotation = 1; case .down: nextRotation = 2; case .left: nextRotation = 3; default: nextRotation = 0 }
                if size != CGSize(width: CGFloat(width), height: CGFloat(height)) || rotation != nextRotation {
                    try configure(width: width, height: height); rotation = nextRotation
                }
                guard let pool = pool else { throw EncodeError.failed }
                var scaled: CVPixelBuffer?
                guard CVPixelBufferPoolCreatePixelBuffer(nil, pool, &scaled) == kCVReturnSuccess, let scaled = scaled else { throw EncodeError.failed }
                let normalized = image.transformed(by: CGAffineTransform(translationX: -extent.minX, y: -extent.minY))
                    .transformed(by: CGAffineTransform(scaleX: CGFloat(width) / extent.width, y: CGFloat(height) / extent.height))
                context.render(normalized, to: scaled)
                lastPixels = scaled; lastInput = pts
                encode(scaled, pts: pts)
            } catch { server.releaseReservation() }
        }
    }
    func requestKeyframe() {
        queue.async {
            self.forceKey = true
            // ReplayKit may be idle on a static screen: re-encode the retained
            // image only as a fresh IDR so a reconnect needn't wait for movement.
            if let pixels = self.lastPixels, self.lastInput.isValid, self.server.reserve() {
                self.lastInput = CMTimeAdd(self.lastInput, CMTime(value: 1, timescale: 1000))
                self.encode(pixels, pts: self.lastInput)
            }
        }
    }
    private func configure(width: Int, height: Int) throws {
        if let previous = session { VTCompressionSessionCompleteFrames(previous, untilPresentationTimeStamp: .invalid); VTCompressionSessionInvalidate(previous) }
        session = nil
        let callback: VTCompressionOutputCallback = { refcon, _, status, _, sample in
            guard let refcon = refcon else { return }
            let encoder = Unmanaged<H264Encoder>.fromOpaque(refcon).takeUnretainedValue()
            guard status == noErr, let sample = sample else { encoder.server.releaseReservation(); return }
            encoder.output(sample)
        }
        let code = VTCompressionSessionCreate(allocator: kCFAllocatorDefault, width: Int32(width), height: Int32(height), codecType: kCMVideoCodecType_H264, encoderSpecification: nil, imageBufferAttributes: nil, compressedDataAllocator: nil, outputCallback: callback, refcon: Unmanaged.passUnretained(self).toOpaque(), compressionSessionOut: &session)
        guard code == noErr, let session = session else { throw EncodeError.failed }
        let properties: [CFString: Any] = [
            kVTCompressionPropertyKey_RealTime: true,
            kVTCompressionPropertyKey_AllowFrameReordering: false,
            kVTCompressionPropertyKey_ProfileLevel: kVTProfileLevel_H264_Baseline_AutoLevel,
            kVTCompressionPropertyKey_ExpectedFrameRate: 30,
            kVTCompressionPropertyKey_AverageBitRate: 3_000_000,
            kVTCompressionPropertyKey_MaxKeyFrameInterval: 30,
            kVTCompressionPropertyKey_MaxKeyFrameIntervalDuration: 1.0
        ]
        guard VTSessionSetProperties(session, propertyDictionary: properties as CFDictionary) == noErr else { throw EncodeError.failed }
        VTCompressionSessionPrepareToEncodeFrames(session)
        let attributes: [CFString: Any] = [kCVPixelBufferPixelFormatTypeKey: kCVPixelFormatType_32BGRA, kCVPixelBufferWidthKey: width, kCVPixelBufferHeightKey: height, kCVPixelBufferIOSurfacePropertiesKey: [:]]
        guard CVPixelBufferPoolCreate(nil, nil, attributes as CFDictionary, &pool) == kCVReturnSuccess else { throw EncodeError.failed }
        size = CGSize(width: CGFloat(width), height: CGFloat(height)); forceKey = true
    }
    private func encode(_ pixels: CVPixelBuffer, pts: CMTime) {
        guard let session = session else { server.releaseReservation(); return }
        let options = forceKey ? [kVTEncodeFrameOptionKey_ForceKeyFrame: true] as CFDictionary : nil
        forceKey = false
        if VTCompressionSessionEncodeFrame(session, imageBuffer: pixels, presentationTimeStamp: pts, duration: CMTime(value: 1, timescale: 30), frameProperties: options, sourceFrameRefcon: nil, infoFlagsOut: nil) != noErr { server.releaseReservation(); forceKey = true }
    }
    private func output(_ sample: CMSampleBuffer) {
        guard let block = CMSampleBufferGetDataBuffer(sample), let format = CMSampleBufferGetFormatDescription(sample) else { server.releaseReservation(); return }
        let attachments = CMSampleBufferGetSampleAttachmentsArray(sample, createIfNecessary: false) as? [[CFString: Any]]
        let key = attachments?.first?[kCMSampleAttachmentKey_NotSync] as? Bool != true
        var nal = Data()
        var lengthSize: Int32 = 4
        if key {
            for index in 0..<2 {
                var pointer: UnsafePointer<UInt8>?, count = 0, parameterCount = 0
                guard CMVideoFormatDescriptionGetH264ParameterSetAtIndex(format, parameterSetIndex: index, parameterSetPointerOut: &pointer, parameterSetSizeOut: &count, parameterSetCountOut: &parameterCount, nalUnitHeaderLengthOut: &lengthSize) == noErr, let pointer = pointer else { server.releaseReservation(); return }
                nal.append(contentsOf: [0, 0, 0, 1]); nal.append(pointer, count: count)
            }
        }
        guard lengthSize == 4 else { server.releaseReservation(); return }
        let length = CMBlockBufferGetDataLength(block)
        var avcc = Data(count: length)
        let copied = avcc.withUnsafeMutableBytes { CMBlockBufferCopyDataBytes(block, atOffset: 0, dataLength: length, destination: $0.baseAddress!) }
        guard copied == noErr else { server.releaseReservation(); return }
        var offset = 0
        while offset + 4 <= length {
            let n = (0..<4).reduce(0) { ($0 << 8) | Int(avcc[offset + $1]) }; offset += 4
            guard n > 0 && offset + n <= length else { server.releaseReservation(); return }
            nal.append(contentsOf: [0, 0, 0, 1]); nal.append(avcc[offset..<offset+n]); offset += n
        }
        guard offset == length && !nal.isEmpty else { server.releaseReservation(); return }
        var body = Data([1, key ? 1 : 0, rotation, 0])
        body.appendBE(UInt32(size.width)); body.appendBE(UInt32(size.height))
        let seconds = CMTimeGetSeconds(CMSampleBufferGetPresentationTimeStamp(sample))
        body.appendBE(UInt64(max(0, seconds * 1_000_000)))
        body.append(nal); server.send(body, key: key)
    }
    func stop() { queue.sync { if let s = session { VTCompressionSessionCompleteFrames(s, untilPresentationTimeStamp: .invalid); VTCompressionSessionInvalidate(s) }; session = nil; lastPixels = nil; pool = nil } }
    private enum EncodeError: Error { case failed }
}

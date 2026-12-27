import ReplayKit
import ImageIO

final class SampleHandler: RPBroadcastSampleHandler {
    private let server = VideoServer()
    private var encoder: H264Encoder?
    private let gate = NSLock()
    private var processing = false
    override func broadcastStarted(withSetupInfo setupInfo: [String: NSObject]?) {
        let encoder = H264Encoder(server: server); self.encoder = encoder
        server.onKeyframe = { [weak encoder] in encoder?.requestKeyframe() }
        do { try server.start() } catch { finishBroadcastWithError(error) }
    }
    override func processSampleBuffer(_ sampleBuffer: CMSampleBuffer, with sampleBufferType: RPSampleBufferType) {
        guard sampleBufferType == .video, let encoder = encoder else { return }
        gate.lock(); if processing { gate.unlock(); return }; processing = true; gate.unlock()
        let raw = (CMGetAttachment(sampleBuffer, key: RPVideoSampleOrientationKey as CFString, attachmentModeOut: nil) as? NSNumber)?.uint32Value ?? 1
        let orientation = CGImagePropertyOrientation(rawValue: raw) ?? .up
        encoder.queue.async { [weak self] in
            encoder.submit(sampleBuffer, orientation: orientation)
            guard let self = self else { return }
            self.gate.lock(); self.processing = false; self.gate.unlock()
        }
    }
    override func broadcastFinished() { encoder?.stop(); server.stop(); encoder = nil }
}

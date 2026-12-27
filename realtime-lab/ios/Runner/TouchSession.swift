import Foundation
import UIKit

@MainActor
final class TouchSession {
    private let injector = H2TouchInjector()
    private var gesture: String?
    private var sequence = -1
    private var point = CGPoint.zero
    private var rotation = 0
    private var received = Date.distantPast
    private var busy = false
    private var watchdog: Timer?
    init() {
        watchdog = Timer.scheduledTimer(withTimeInterval: 0.1, repeats: true) { [weak self] _ in
            Task { @MainActor in
                guard let self = self, self.gesture != nil, !self.busy, Date().timeIntervalSince(self.received) > 0.8 else { return }
                try? await self.release()
            }
        }
    }
    func handle(method: String, params: [String: Any]) async throws -> [String: Any] {
        if method == "lab.status" { return ["protocol": 1, "touchAvailable": H2TouchInjector.isAvailable(), "liveTouch": "experimental-continuation", "held": gesture != nil] }
        if method == "lab.release" { try await release(); return ["released": true] }
        guard method == "lab.touch" else { throw LabError.message("Method không hỗ trợ") }
        guard !busy, let phase = params["phase"] as? String, ["down", "move", "up", "cancel"].contains(phase),
            let id = params["gesture"] as? String, !id.isEmpty, id.count <= 80,
            let seq = params["sequence"] as? Int, seq >= 0,
            let x = params["x"] as? Double, let y = params["y"] as? Double,
            x.isFinite, y.isFinite, (0...1).contains(x), (0...1).contains(y) else { throw LabError.message("Touch không hợp lệ hoặc đang xử lý") }
        let turns = params["rotation"] as? Int ?? 0
        guard (0...3).contains(turns) else { throw LabError.message("Hướng màn hình không hợp lệ") }
        if phase == "down" {
            guard gesture == nil && seq == 0 else { throw LabError.message("Đã có contact hoặc DOWN sai sequence") }
            rotation = turns
        } else {
            guard id == gesture && seq > sequence else { throw LabError.message("Sai gesture hoặc thứ tự sự kiện") }
            if turns != rotation { try await release(); throw LabError.message("Màn hình đã xoay; gesture đã dừng") }
        }
        let target = nativePoint(x: x, y: y, turns: turns)
        received = Date(); busy = true
        defer { busy = false }
        let previous = phase == "down" ? target : point
        // Record before delivery so the watchdog can attempt cleanup after an uncertain failure.
        if phase == "down" { gesture = id }
        point = target
        let start = Date()
        try await submit(phase: phase, from: previous, to: target)
        point = target; sequence = seq
        if phase == "up" || phase == "cancel" { gesture = nil; sequence = -1 }
        return ["submitted": true, "experimental": true, "sequence": seq, "synthesisMs": Date().timeIntervalSince(start) * 1000]
    }
    func release() async throws {
        guard gesture != nil else { return }
        guard !busy else { throw LabError.message("Chờ thao tác đang xử lý trước khi nhả") }
        busy = true; defer { busy = false }
        try await submit(phase: "cancel", from: point, to: point)
        gesture = nil; sequence = -1
    }
    private func submit(phase: String, from: CGPoint, to: CGPoint) async throws {
        try await withCheckedThrowingContinuation { (continuation: CheckedContinuation<Void, Error>) in
            let reply = SynthesisReply(continuation)
            // A private daemon callback can stall. Bound the wait so busy clears
            // and the watchdog is still able to ATTEMPT a final release.
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.6) {
                reply.finish(LabError.message("XCTest không trả lời trong 600 ms; cần kiểm tra contact trên iPhone"))
            }
            injector.submit(phase: phase, from: from, to: to) { error in
                reply.finish(error)
            }
        }
    }
    private func nativePoint(x: Double, y: Double, turns: Int) -> CGPoint {
        let native = UIScreen.main.nativeBounds.size
        let width = min(native.width, native.height) / UIScreen.main.nativeScale
        let height = max(native.width, native.height) / UIScreen.main.nativeScale
        let p: (Double, Double)
        switch turns { case 1: p = (y, 1-x); case 2: p = (1-x, 1-y); case 3: p = (1-y, x); default: p = (x, y) }
        return CGPoint(x: CGFloat(p.0) * width, y: CGFloat(p.1) * height)
    }
}
private final class SynthesisReply {
    private let lock = NSLock()
    private var continuation: CheckedContinuation<Void, Error>?
    init(_ continuation: CheckedContinuation<Void, Error>) { self.continuation = continuation }
    func finish(_ error: Error?) {
        lock.lock(); let pending = continuation; continuation = nil; lock.unlock()
        guard let pending = pending else { return }
        if let error = error { pending.resume(throwing: error) } else { pending.resume() }
    }
}
enum LabError: LocalizedError {
    case message(String)
    var errorDescription: String? { if case let .message(text) = self { return text }; return nil }
}

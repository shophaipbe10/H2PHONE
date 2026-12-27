import XCTest
import Foundation
import UIKit

final class H2EventProbeRunner: XCTestCase {
    @MainActor func testServe() async throws {
        continueAfterFailure = false
        let session = ProbeSession()
        let server = ProbeHTTP { request in try await session.handle(request) }
        try server.start(port: 12016)
        // Do not launch an app or synthesize touch until an explicit RPC.
        while !Task.isCancelled { try await Task.sleep(nanoseconds: 1_000_000_000) }
        _ = server
    }
}

@MainActor
final class ProbeSession {
    private let injector = ProbeInjector()
    private var gesture: String?
    private var sequence = -1
    private var point = CGPoint.zero
    private var mode = "fresh-suffix"
    private var busy = false
    private var quarantined = false
    private var lastInput = ProcessInfo.processInfo.systemUptime
    private var watchdog: Timer?
    init() {
        watchdog = Timer.scheduledTimer(withTimeInterval: 0.2, repeats: true) { [weak self] _ in
            Task { @MainActor in
                guard let self, self.gesture != nil, !self.busy, !self.quarantined,
                      ProcessInfo.processInfo.systemUptime - self.lastInput > 3 else { return }
                // One cleanup attempt, never an endless replay of a failed UP.
                self.busy = true
                defer { self.busy = false; self.gesture = nil }
                do { try await self.submit("up", from: self.point, to: self.point) }
                catch { self.quarantined = true }
            }
        }
    }
    func handle(_ request: [String: Any]) async throws -> [String: Any] {
        let method = request["method"] as? String ?? ""
        if method == "caps" { return ProbeInjector.capabilities() as? [String: Any] ?? [:] }
        if method == "observe" || method == "reset" { return try await observe(method) }
        guard !busy, !quarantined else { throw ProbeError.message("Synthesis pending or uncertain; restart runner before more input") }
        if method == "prepare" {
            guard gesture == nil else { throw ProbeError.message("Release requested contact first") }
            XCUIDevice.shared.orientation = .portrait
            XCUIApplication(bundleIdentifier: "dev.h2phone.eventprobe").launch()
            return ["launched": true, "liveTouchProven": false]
        }
        if method == "baseline" {
            guard gesture == nil else { throw ProbeError.message("Release requested contact first") }
            busy = true; defer { busy = false }
            let bounds = UIScreen.main.bounds
            do { try await submit("baseline", from: CGPoint(x: bounds.width * 0.5, y: bounds.height * 0.70), to: CGPoint(x: bounds.width * 0.5, y: bounds.height * 0.35)) }
            catch { quarantined = true; throw error }
            return ["submitted": true, "kind": "complete_record_control", "observed": try await observe("observe"), "liveTouchProven": false]
        }
        guard method == "touch", let phase = request["phase"] as? String, ["down", "move", "up"].contains(phase),
              let id = request["gesture"] as? String, !id.isEmpty, id.count <= 80,
              let seq = request["sequence"] as? Int, seq >= 0,
              let x = request["x"] as? Double, let y = request["y"] as? Double,
              x.isFinite, y.isFinite, (0...1).contains(x), (0...1).contains(y) else { throw ProbeError.message("Invalid touch request") }
        if phase == "down" {
            guard gesture == nil, seq == 0, let requestedMode = request["mode"] as? String,
                  ["fresh-suffix", "retained-suffix"].contains(requestedMode) else { throw ProbeError.message("Invalid mode, duplicate DOWN or sequence") }
            mode = requestedMode; gesture = id
        } else {
            guard gesture == id, seq == sequence + 1 else { throw ProbeError.message("Mismatched contact or sequence") }
        }
        busy = true; defer { busy = false }
        let bounds = UIScreen.main.bounds
        let target = CGPoint(x: bounds.width * CGFloat(x), y: bounds.height * CGFloat(y))
        let previous = phase == "down" ? target : point
        point = target; lastInput = ProcessInfo.processInfo.systemUptime
        do { try await submit(phase, from: previous, to: target) }
        catch { quarantined = true; throw error }
        sequence = seq
        if phase == "up" { gesture = nil; sequence = -1 }
        return ["submitted": true, "requestedHeld": gesture != nil, "mode": mode,
                "sequence": seq, "observed": try await observe("observe"), "liveTouchProven": false]
    }
    private func observe(_ method: String) async throws -> [String: Any] {
        var request = URLRequest(url: URL(string: "http://127.0.0.1:12017/probe")!)
        request.httpMethod = "POST"; request.timeoutInterval = 1.5
        request.setValue("application/json", forHTTPHeaderField: "Content-Type")
        request.httpBody = try JSONSerialization.data(withJSONObject: ["method": method])
        let (data, _) = try await URLSession.shared.data(for: request)
        guard let response = try JSONSerialization.jsonObject(with: data) as? [String: Any],
              let result = response["result"] as? [String: Any] else { throw ProbeError.message("Receiver not ready; prepare app first or inspect its error") }
        return result
    }
    private func submit(_ phase: String, from: CGPoint, to: CGPoint) async throws {
        try await withCheckedThrowingContinuation { (continuation: CheckedContinuation<Void, Error>) in
            let gate = ReplyGate(continuation)
            DispatchQueue.main.asyncAfter(deadline: .now() + 2) {
                gate.finish(ProbeError.message("Synthesis callback timed out; no automatic retry"))
            }
            injector.submit(phase, mode: mode, from: from, to: to) { error in gate.finish(error) }
        }
    }
}

private final class ReplyGate {
    private let lock = NSLock()
    private var continuation: CheckedContinuation<Void, Error>?
    init(_ continuation: CheckedContinuation<Void, Error>) { self.continuation = continuation }
    func finish(_ error: Error?) {
        lock.lock(); let pending = continuation; continuation = nil; lock.unlock()
        guard let pending else { return }
        if let error { pending.resume(throwing: error) } else { pending.resume() }
    }
}

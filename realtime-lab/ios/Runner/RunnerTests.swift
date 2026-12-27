import XCTest

final class H2LabRunner: XCTestCase {
    @MainActor
    func testServe() async throws {
        continueAfterFailure = true
        let server = RpcServer(); try server.start()
        // Keep the test plan alive while Network.framework services RPCs.
        while !Task.isCancelled { try await Task.sleep(nanoseconds: 1_000_000_000) }
        _ = server
    }
}

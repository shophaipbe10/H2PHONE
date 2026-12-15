import Foundation

final class SendableProgressRelay: @unchecked Sendable {
    private let handler: DeviceOperationProgress

    init(handler: @escaping DeviceOperationProgress) {
        self.handler = handler
    }

    func report(_ message: String) {
        let handler = handler
        let completion = DispatchSemaphore(value: 0)
        Task { @MainActor in
            handler(message)
            completion.signal()
        }
        completion.wait()
    }
}

struct SendableBackupRecord: Sendable {
    let bundleID: String
    let bytes: Int64?
}

enum DeviceProfileActivator {
    static func activate(_ profile: DeviceProfile) throws {
#if THEOS
        var failure: NSString?
        if profile.isOriginal {
            guard H2ProfileActivationService.restoreOriginal(withFailureMessage: &failure) else {
                throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể khôi phục profile gốc.")
            }
        } else {
            guard let generated = profile.generatedProfile else { throw DeviceServiceError.missingProfileConfiguration }
            guard H2ProfileActivationService.activateProfile(generated.activationPayload(profile.localization), enabledApps: profile.enabledAppIDs, failureMessage: &failure) else {
                throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể áp dụng Device Profile.")
            }
        }
        H2ProfileActivationService.logDiagnostic("Profile activation completed: actual slot=\(profile.id.uuidString), original=\(profile.isOriginal)")
#else
        throw DeviceServiceError.unavailable
#endif
    }
}

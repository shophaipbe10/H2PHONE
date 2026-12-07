import Foundation

struct InstalledAppDeviceService: DeviceService {
    private static let dataSizeQueue = DispatchQueue(label: "com.h2phone.data-size", qos: .utility)
    private let changeService: ProfileChangeService
    private let restoreService: ProfileRestoreService

    init(
        changeService: ProfileChangeService = ProfileChangeService(),
        restoreService: ProfileRestoreService = ProfileRestoreService()
    ) {
        self.changeService = changeService
        self.restoreService = restoreService
    }

    func discoveredApps() async throws -> [TargetApp] {
#if THEOS
        return await withCheckedContinuation { continuation in
            DispatchQueue.global(qos: .userInitiated).async {
                let apps = H2InstalledAppService.installedApplications().compactMap { record -> TargetApp? in
                    guard let bundleID = record["id"] as? String,
                          let name = record["name"] as? String else { return nil }
                    return TargetApp(
                        id: bundleID,
                        name: name,
                        symbol: "app.fill",
                        dataBytes: nil,
                        backupEligible: (record["backupEligible"] as? NSNumber)?.boolValue ?? false,
                        fakeInfo: (record["fakeInfo"] as? NSNumber)?.boolValue ?? false,
                        backupData: false
                    )
                }
                continuation.resume(returning: apps)
            }
        }
#else
        throw DeviceServiceError.unavailable
#endif
    }

    func setFakeInfo(enabled: Bool, bundleID: String) throws {
#if THEOS
        var failure: NSString?
        guard H2ProfileActivationService.setAppEnabled(enabled, bundleID: bundleID, failureMessage: &failure) else {
            throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể cập nhật Fake Info cho ứng dụng.")
        }
#else
        throw DeviceServiceError.unavailable
#endif
    }

    func dataSize(for bundleID: String) async -> Int64? {
#if THEOS
        return await withCheckedContinuation { continuation in
            Self.dataSizeQueue.async {
                continuation.resume(returning: H2InstalledAppService.dataSize(forBundleID: bundleID)?.int64Value)
            }
        }
#else
        return nil
#endif
    }

    func change(to name: String, currentProfile: DeviceProfile, apps: [TargetApp], settings: ProfileGenerationSettings, progress: @escaping DeviceOperationProgress) async throws -> DeviceChangeResult {
        try await changeService.run(name: name, currentProfile: currentProfile, apps: apps, settings: settings, progress: progress)
    }

    func restore(_ profile: DeviceProfile, currentProfile: DeviceProfile, apps: [TargetApp], backupCurrent: Bool, progress: @escaping DeviceOperationProgress) async throws -> [ProfileAppBackup] {
        try await restoreService.run(profile, currentProfile: currentProfile, apps: apps, backupCurrent: backupCurrent, progress: progress)
    }

    func deleteBackup(for profile: DeviceProfile) async throws {
#if THEOS
        var failure: NSString?
        guard H2AppDataBackupService.deleteBackup(forProfileID: profile.id.uuidString, failureMessage: &failure) else {
            throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể xóa snapshot profile.")
        }
#else
        throw DeviceServiceError.unavailable
#endif
    }
}

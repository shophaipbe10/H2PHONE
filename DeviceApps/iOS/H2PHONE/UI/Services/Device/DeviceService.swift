import Foundation

typealias DeviceOperationProgress = @MainActor @Sendable (String) -> Void

struct DeviceChangeResult: Sendable {
    let profile: DeviceProfile
    let departedProfileBackups: [ProfileAppBackup]
}

protocol DeviceService {
    func discoveredApps() async throws -> [TargetApp]
    func dataSize(for bundleID: String) async -> Int64?
    func setFakeInfo(enabled: Bool, bundleID: String) throws
    func change(to name: String, currentProfile: DeviceProfile, apps: [TargetApp], settings: ProfileGenerationSettings, progress: @escaping DeviceOperationProgress) async throws -> DeviceChangeResult
    func restore(_ profile: DeviceProfile, currentProfile: DeviceProfile, apps: [TargetApp], backupCurrent: Bool, progress: @escaping DeviceOperationProgress) async throws -> [ProfileAppBackup]
    func deleteBackup(for profile: DeviceProfile) async throws
}

struct UnavailableDeviceService: DeviceService {
    func discoveredApps() async throws -> [TargetApp] { throw DeviceServiceError.unavailable }
    func dataSize(for bundleID: String) async -> Int64? { nil }
    func setFakeInfo(enabled: Bool, bundleID: String) throws { throw DeviceServiceError.unavailable }
    func change(to name: String, currentProfile: DeviceProfile, apps: [TargetApp], settings: ProfileGenerationSettings, progress: @escaping DeviceOperationProgress) async throws -> DeviceChangeResult { throw DeviceServiceError.unavailable }
    func restore(_ profile: DeviceProfile, currentProfile: DeviceProfile, apps: [TargetApp], backupCurrent: Bool, progress: @escaping DeviceOperationProgress) async throws -> [ProfileAppBackup] { throw DeviceServiceError.unavailable }
    func deleteBackup(for profile: DeviceProfile) async throws { throw DeviceServiceError.unavailable }
}

import Foundation

struct ProfileChangeService {
    private let generator: DeviceProfileGenerationService

    init(generator: DeviceProfileGenerationService = DeviceProfileGenerationService()) {
        self.generator = generator
    }

    func run(name: String, currentProfile: DeviceProfile, apps: [TargetApp], settings: ProfileGenerationSettings, progress: @escaping DeviceOperationProgress) async throws -> DeviceChangeResult {
#if THEOS
        let generated = try generator.generate(settings: settings)
        let localization = settings.localization ?? ProfileLocalization()
        let enabledApps = apps.filter(\.fakeInfo).map(\.id)
        let profileID = UUID()
        let transaction = ProfileBackupTransaction(apps: apps, enabled: true, progress: progress)
        let records = try await Task.detached(priority: .userInitiated) {
            H2ProfileActivationService.logDiagnostic("Profile operation: Change, departing slot=\(currentProfile.id.uuidString), original=\(currentProfile.isOriginal), staging=\(transaction.stagingID), target slot=\(profileID.uuidString), target device UUID=\(generated.uuid)")
            do {
                let records = try transaction.backupAndClean()
                transaction.relay.report("Đang áp dụng profile mới…")
                var failure: NSString?
                guard H2ProfileActivationService.activateProfile(generated.activationPayload(localization), enabledApps: enabledApps, failureMessage: &failure) else {
                    throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể áp dụng Device Profile.")
                }
                try transaction.finish(departingProfileID: currentProfile.id)
                return records
            } catch {
                transaction.rollbackStagingIfNeeded()
                try? DeviceProfileActivator.activate(currentProfile)
                throw error
            }
        }.value

        let digits = name.components(separatedBy: CharacterSet.decimalDigits.inverted).joined()
        let payload = generated.activationPayload(localization)
        let profile = DeviceProfile(
            id: profileID,
            number: Int(digits) ?? 0,
            createdAt: Date(),
            model: generated.marketingName,
            ios: generated.iosVersion,
            carrier: payload["carrier"] as? String ?? "",
            region: payload["country"] as? String ?? "",
            uptime: nil,
            backedUpApps: [],
            isOriginal: false,
            generatedProfile: generated,
            enabledAppIDs: enabledApps
        )
        return DeviceChangeResult(profile: profile, departedProfileBackups: transaction.profileBackups(from: records))
#else
        throw DeviceServiceError.unavailable
#endif
    }
}

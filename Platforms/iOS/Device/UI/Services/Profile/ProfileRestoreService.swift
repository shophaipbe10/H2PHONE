import Foundation

struct ProfileRestoreService {
    func run(_ profile: DeviceProfile, currentProfile: DeviceProfile, apps: [TargetApp], backupCurrent: Bool, progress: @escaping DeviceOperationProgress) async throws -> [ProfileAppBackup] {
#if THEOS
        let transaction = ProfileBackupTransaction(apps: apps, enabled: backupCurrent, progress: progress)
        let records = try await Task.detached(priority: .userInitiated) {
            ProfileActivationService.logDiagnostic("Profile operation: Restore, departing slot=\(currentProfile.id.uuidString), staging=\(transaction.stagingID), backupCurrent=\(backupCurrent), target slot=\(profile.id.uuidString), target original=\(profile.isOriginal)")
            do {
                let records = try transaction.backupAndClean()
                transaction.relay.report("Đang áp dụng cấu hình profile…")
                try DeviceProfileActivator.activate(profile)
                if AppDataBackupService.hasBackup(forProfileID: profile.id.uuidString) {
                    transaction.relay.report("Đang khôi phục dữ liệu profile…")
                    var failure: NSString?
                    guard AppDataBackupService.rollbackProfileID(profile.id.uuidString, failureMessage: &failure) else {
                        throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể khôi phục dữ liệu profile.")
                    }
                } else {
                    ProfileActivationService.logDiagnostic("Profile operation: No snapshot for target slot=\(profile.id.uuidString); no app data restored")
                }
                try transaction.finish(departingProfileID: currentProfile.id)
                return records
            } catch {
                transaction.rollbackStagingIfNeeded()
                try? DeviceProfileActivator.activate(currentProfile)
                throw error
            }
        }.value
        return transaction.profileBackups(from: records)
#else
        throw DeviceServiceError.unavailable
#endif
    }
}

import Foundation

struct ProfileBackupTransaction: Sendable {
    let stagingID = UUID().uuidString
    let backupApps: [TargetApp]
    let relay: SendableProgressRelay

    var bundleIDs: [String] { backupApps.map(\.id) }

    init(apps: [TargetApp], enabled: Bool, progress: @escaping DeviceOperationProgress) {
        backupApps = enabled ? apps.filter { $0.backupData && $0.backupEligible } : []
        relay = SendableProgressRelay(handler: progress)
    }

    func backupAndClean() throws -> [SendableBackupRecord] {
#if THEOS
        var failure: NSString?
        guard let nativeRecords = H2AppDataBackupService.backupAndCleanBundleIDs(
            bundleIDs,
            profileID: stagingID,
            progress: { message in relay.report(message) },
            failureMessage: &failure
        ) else {
            throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể backup dữ liệu ứng dụng.")
        }
        return nativeRecords.compactMap { record -> SendableBackupRecord? in
            guard let bundleID = record["bundleID"] as? String else { return nil }
            return SendableBackupRecord(bundleID: bundleID, bytes: (record["bytes"] as? NSNumber)?.int64Value)
        }
#else
        throw DeviceServiceError.unavailable
#endif
    }

    func finish(departingProfileID: UUID) throws {
#if THEOS
        relay.report("Đang hoàn tất…")
        var failure: NSString?
        guard H2AppDataBackupService.finishProfileID(stagingID, failureMessage: &failure) else {
            throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể hoàn tất snapshot.")
        }
        failure = nil
        if bundleIDs.isEmpty {
            _ = H2AppDataBackupService.deleteBackup(forProfileID: stagingID, failureMessage: &failure)
        } else {
            guard H2AppDataBackupService.promoteBackup(fromProfileID: stagingID, toProfileID: departingProfileID.uuidString, failureMessage: &failure) else {
                throw DeviceServiceError.nativeFailure((failure as String?) ?? "Không thể lưu snapshot profile.")
            }
        }
#else
        throw DeviceServiceError.unavailable
#endif
    }

    func rollbackStagingIfNeeded() {
#if THEOS
        guard H2AppDataBackupService.hasBackup(forProfileID: stagingID) else { return }
        var ignoredFailure: NSString?
        _ = H2AppDataBackupService.rollbackProfileID(stagingID, failureMessage: &ignoredFailure)
#endif
    }

    func profileBackups(from records: [SendableBackupRecord]) -> [ProfileAppBackup] {
        records.compactMap { record -> ProfileAppBackup? in
            guard let app = backupApps.first(where: { $0.id == record.bundleID }) else { return nil }
            return ProfileAppBackup(bundleID: record.bundleID, name: app.name, dataBytes: record.bytes)
        }
    }
}

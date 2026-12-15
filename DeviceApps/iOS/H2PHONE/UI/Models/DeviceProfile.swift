import Foundation

struct ProfileAppBackup: Codable, Identifiable, Hashable, Sendable {
    let bundleID: String
    let name: String
    let dataBytes: Int64?

    var id: String { bundleID }
}

struct DeviceProfile: Codable, Identifiable, Hashable, Sendable {
    let id: UUID
    let number: Int
    let createdAt: Date
    let model: String
    let ios: String
    let carrier: String
    let region: String
    let uptime: String?
    var backedUpApps: [ProfileAppBackup]
    let isOriginal: Bool
    let generatedProfile: GeneratedDeviceProfile?
    let enabledAppIDs: [String]
    var localization: ProfileLocalization?
    var displayCarrier: String { localization?.countryPreset?.network.carrier ?? carrier }
    var displayRegion: String { localization?.country ?? region }
    var creationText: String { localization?.dateText(createdAt) ?? createdAt.h2Text }

    init(id: UUID, number: Int, createdAt: Date, model: String, ios: String, carrier: String, region: String, uptime: String?, backedUpApps: [ProfileAppBackup], isOriginal: Bool, generatedProfile: GeneratedDeviceProfile? = nil, enabledAppIDs: [String] = []) {
        self.id = id
        self.number = number
        self.createdAt = createdAt
        self.model = model
        self.ios = ios
        self.carrier = carrier
        self.region = region
        self.uptime = uptime
        self.backedUpApps = backedUpApps
        self.isOriginal = isOriginal
        self.generatedProfile = generatedProfile
        self.enabledAppIDs = enabledAppIDs
    }

    var name: String { String(format: "Profile #%02d", number) }
    var backupCount: Int { backedUpApps.count }
    var backupBytes: Int64? {
        guard backedUpApps.allSatisfy({ $0.dataBytes != nil }) else { return nil }
        return backedUpApps.compactMap(\.dataBytes).reduce(0, +)
    }
}

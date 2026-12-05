import Foundation

struct TargetApp: Identifiable, Hashable, Sendable {
    let id: String
    let name: String
    let symbol: String
    var dataBytes: Int64?
    let backupEligible: Bool
    var fakeInfo: Bool
    var backupData: Bool

    var isSelected: Bool { fakeInfo || backupData }

    static func == (lhs: TargetApp, rhs: TargetApp) -> Bool {
        lhs.id == rhs.id &&
        lhs.name == rhs.name &&
        lhs.symbol == rhs.symbol &&
        lhs.dataBytes == rhs.dataBytes &&
        lhs.backupEligible == rhs.backupEligible &&
        lhs.fakeInfo == rhs.fakeInfo &&
        lhs.backupData == rhs.backupData
    }

    func hash(into hasher: inout Hasher) {
        hasher.combine(id)
        hasher.combine(backupEligible)
        hasher.combine(fakeInfo)
        hasher.combine(backupData)
    }
}

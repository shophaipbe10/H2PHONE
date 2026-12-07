#if DEBUG
import Foundation

enum PreviewData {
    static let profiles: [DeviceProfile] = [
        .init(
            id: UUID(uuidString: "00000000-0000-0000-0000-000000000001")!,
            number: 1,
            createdAt: Date(timeIntervalSince1970: 1_795_576_200),
            model: "iPhone 15 Pro Max",
            ios: "18.0",
            carrier: "Viettel",
            region: "Việt Nam",
            uptime: "4 ngày",
            backedUpApps: [
                .init(bundleID: "com.zhiliaoapp.musically", name: "TikTok", dataBytes: 350_000_000)
            ],
            isOriginal: false
        ),
        .init(
            id: UUID(uuidString: "00000000-0000-0000-0000-000000000002")!,
            number: 0,
            createdAt: Date(timeIntervalSince1970: 1_795_490_000),
            model: "iPhone XS",
            ios: "16.1",
            carrier: "Viettel",
            region: "Việt Nam",
            uptime: nil,
            backedUpApps: [],
            isOriginal: true
        )
    ]

    static let apps: [TargetApp] = [
        .init(id: "com.zhiliaoapp.musically", name: "TikTok", symbol: "music.note", dataBytes: 350_000_000, backupEligible: true, fakeInfo: true, backupData: true),
        .init(id: "com.burbn.instagram", name: "Instagram", symbol: "camera", dataBytes: 310_000_000, backupEligible: true, fakeInfo: true, backupData: false),
        .init(id: "com.facebook.Facebook", name: "Facebook", symbol: "person.2.fill", dataBytes: 420_000_000, backupEligible: true, fakeInfo: false, backupData: false)
    ]
}
#endif

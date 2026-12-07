import SwiftUI
import UIKit

@objc(H2RootViewControllerFactory)
public final class H2RootViewControllerFactory: NSObject {
    // Stable internal slot for the Original profile. This is not a device or hardware UUID.
    private static let originalProfileSlotID = UUID(uuidString: "00000000-0000-4000-8000-000000000001")!

    @MainActor
    @objc public static func makeRootViewController() -> UIViewController {
        let original = DeviceProfile(
            id: originalProfileSlotID,
            number: 0,
            createdAt: Date(),
            model: UIDevice.current.model,
            ios: UIDevice.current.systemVersion,
            carrier: "Hiện tại",
            region: Locale.current.region?.identifier ?? "Hiện tại",
            uptime: nil,
            backedUpApps: [],
            isOriginal: true
        )
        let store = H2Store(deviceService: InstalledAppDeviceService(), profiles: [original], apps: [])
        let rootView = RootView().environmentObject(store)
        return UIHostingController(rootView: rootView)
    }
}

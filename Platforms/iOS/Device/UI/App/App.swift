import SwiftUI

#if !THEOS
@main
struct Application: App {
    @StateObject private var store = Store(deviceService: UnavailableDeviceService())
    var body: some Scene {
        WindowGroup { RootView().environmentObject(store) }
    }
}
#endif

import SwiftUI

#if !THEOS
@main
struct H2App: App {
    @StateObject private var store = H2Store(deviceService: UnavailableDeviceService())
    var body: some Scene {
        WindowGroup { RootView().environmentObject(store) }
    }
}
#endif

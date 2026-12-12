import SwiftUI

struct RootView: View {
    @EnvironmentObject private var store: H2Store
    @State private var tab = 0
    @State private var rollbackTarget: DeviceProfile?

    var body: some View {
        TabView(selection: $tab) {
            DashboardView(tab: $tab)
                .tabItem { Label("Home", systemImage: "house.fill") }.tag(0)
            ProxyView()
                .tabItem { Label("Proxy", systemImage: "network") }.tag(1)
            NavigationStack { ProfilesView(rollbackTarget: $rollbackTarget) }
                .tabItem { Label("Profile", systemImage: "person.text.rectangle.fill") }.tag(2)
            AppsView()
                .tabItem { Label("Apps", systemImage: "square.grid.2x2.fill") }.tag(3)
            NavigationStack { ProfileSettingsView() }
                .tabItem { Label("Settings", systemImage: "slider.horizontal.3") }.tag(4)
        }
        .tint(Palette.blue)
        .task { await store.discoverIfNeeded() }
        .alert(
            "Quay lại Profile?",
            isPresented: Binding(
                get: { rollbackTarget != nil },
                set: { if !$0 { rollbackTarget = nil } }
            ),
            presenting: rollbackTarget
        ) { profile in
            Button("Hủy", role: .cancel) { rollbackTarget = nil }
            Button("Backup & quay lại") {
                rollbackTarget = nil
                Task { _ = await store.restore(profile, backupCurrent: true) }
            }
        } message: { profile in
            Text("H2 sẽ backup dữ liệu của profile hiện tại trước khi quay lại \(profile.name) — \(profile.model), iOS \(profile.ios).")
        }
        .alert("Trạng thái", isPresented: operationAlertBinding) {
            Button("Đóng", role: .cancel) { store.operation = .idle }
        } message: {
            switch store.operation {
            case .unavailable(let value), .error(let value), .success(let value): Text(value)
            default: Text("")
            }
        }
        .overlay {
            if case .loading(let message) = store.operation {
                ZStack {
                    Color.black.opacity(0.2).ignoresSafeArea()
                    ProgressView(message)
                        .padding(28)
                        .background(.white, in: RoundedRectangle(cornerRadius: 18))
                }
            }
        }
    }

    private var operationAlertBinding: Binding<Bool> {
        Binding(
            get: {
                switch store.operation {
                case .success, .error, .unavailable: return true
                default: return false
                }
            },
            set: { if !$0 { store.operation = .idle } }
        )
    }
}

#if DEBUG
struct RootView_Previews: PreviewProvider {
    static var previews: some View {
        RootView().environmentObject(H2Store(
            deviceService: UnavailableDeviceService(),
            profiles: PreviewData.profiles,
            apps: PreviewData.apps
        ))
    }
}
#endif

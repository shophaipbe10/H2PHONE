import SwiftUI

struct DashboardView: View {
    @EnvironmentObject private var store: H2Store
    @Binding var tab: Int
    @Binding var rollbackTarget: DeviceProfile?
    @State private var showProfiles = false
    @State private var isChanging = false
    @State private var pairingCode: String?

    var body: some View {
        NavigationStack {
            ScrollView {
                VStack(alignment: .leading, spacing: 20) {
                    if let profile = store.active {
                        H2Card {
                            VStack(alignment: .leading, spacing: 14) {
                                HStack(alignment: .top, spacing: 14) {
                                    PhoneGlyph()
                                    VStack(alignment: .leading, spacing: 5) {
                                        HStack { Text(profile.name).font(.title2.bold()); StatusBadge(text: "Đang dùng") }
                                        Text("Tạo: \(profile.createdAt.h2Text)").font(.subheadline).foregroundStyle(.secondary)
                                    }
                                    Spacer(minLength: 0)
                                }
                                LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible())], spacing: 8) {
                                    metric("iphone", profile.model, "Model")
                                    metric("info.circle", "iOS \(profile.ios)", "iOS")
                                    metric("antenna.radiowaves.left.and.right", profile.carrier, "Nhà mạng")
                                    metric("location", profile.region, "Vùng / IP")
                                }
                                if let uptime = profile.uptime {
                                    Label("Uptime: \(uptime)", systemImage: "clock").font(.caption).foregroundStyle(.secondary)
                                }
                            }
                        }
                        .background(Palette.pale, in: RoundedRectangle(cornerRadius: 18))
                    } else {
                        EmptyState(title: "Chưa có Profile", symbol: "iphone")
                    }

                    Button { tab = 1 } label: {
                        H2Card {
                            HStack(spacing: 12) {
                                Image(systemName: "square.stack.3d.up.fill").foregroundStyle(Palette.blue)
                                VStack(alignment: .leading, spacing: 3) {
                                    Text("Đang áp dụng cho \(store.selectedApps.count) ứng dụng").font(.subheadline.bold())
                                    Text(store.selectedApps.map(\.name).joined(separator: ", ")).font(.caption).foregroundStyle(.secondary).lineLimit(1)
                                }
                                Spacer()
                                Image(systemName: "chevron.right")
                            }
                        }
                    }
                    .buttonStyle(.plain)

                    H2Card {
                        VStack(alignment: .leading, spacing: 10) {
                            HStack {
                                Label("Điều khiển máy tính", systemImage: "desktopcomputer")
                                    .font(.headline)
                                Spacer()
                                Button { loadPairingCode() } label: { Image(systemName: "arrow.clockwise") }
                                    .accessibilityLabel("Tải lại mã ghép đôi")
                            }
                            if let pairingCode {
                                Text(pairingCode)
                                    .font(.system(.title2, design: .monospaced).bold())
                                    .textSelection(.enabled)
                                Text("Dùng mã này để ghép đôi qua USB hoặc Wi‑Fi. Cổng: 29482")
                                    .font(.caption).foregroundStyle(.secondary)
                            } else {
                                Text("Agent chưa tạo mã ghép đôi. Cài lại gói rồi tải lại.")
                                    .font(.caption).foregroundStyle(.red)
                            }
                        }
                    }

                    Button {
                        isChanging = true
                        Task {
                            _ = await store.change(name: store.nextName)
                            isChanging = false
                        }
                    } label: {
                        Label(isChanging ? "Đang Change…" : "Change", systemImage: "arrow.triangle.2.circlepath")
                            .font(.title3.bold()).frame(maxWidth: .infinity).padding(17)
                            .foregroundStyle(.white).background(Palette.blue, in: RoundedRectangle(cornerRadius: 16))
                    }
                    .disabled(store.apps.filter(\.fakeInfo).isEmpty || isChanging)

                    VStack(alignment: .leading, spacing: 12) {
                        HStack {
                            Text("Profile gần đây").font(.title3.bold())
                            Spacer()
                            Button("Xem tất cả") { showProfiles = true }.font(.subheadline)
                        }
                        let recent = store.profiles.filter { $0.id != store.activeID }.sorted { $0.createdAt > $1.createdAt }.prefix(3)
                        if recent.isEmpty { Text("Chưa có profile gần đây").foregroundStyle(.secondary).padding() }
                        ForEach(Array(recent)) { profile in
                            H2Card {
                                HStack(spacing: 12) {
                                    PhoneGlyph()
                                    VStack(alignment: .leading, spacing: 4) {
                                        Text(profile.name).font(.headline)
                                        Text(profile.createdAt.h2Text).font(.caption).foregroundStyle(.secondary)
                                        Text("\(profile.model) • iOS \(profile.ios)").font(.caption)
                                    }
                                    Spacer(minLength: 4)
                                }
                            }
                            .contentShape(RoundedRectangle(cornerRadius: 18))
                            .onTapGesture { rollbackTarget = profile }
                            .accessibilityAddTraits(.isButton)
                            .accessibilityLabel("Quay lại \(profile.name)")
                        }
                    }
                }
                .padding(20)
            }
            .background(Palette.background)
            .foregroundStyle(Palette.ink)
            .navigationBarTitleDisplayMode(.inline)
            .navigationDestination(isPresented: $showProfiles) { ProfilesView(rollbackTarget: $rollbackTarget) }
            .toolbar {
                ToolbarItem(placement: .principal) {
                    HStack(spacing: 7) {
                        H2BrandIcon().frame(width: 28, height: 28).clipShape(RoundedRectangle(cornerRadius: 7, style: .continuous))
                        Text("H2").font(.headline.bold())
                    }
                    .accessibilityElement(children: .combine)
                    .accessibilityLabel("H2")
                }
            }
            .onAppear { loadPairingCode() }
        }
    }

    private func loadPairingCode() {
        let path = "/var/mobile/Library/Preferences/com.h2phone.remote.plist"
        pairingCode = (NSDictionary(contentsOfFile: path)?["pairingCode"] as? String)
    }

    private func metric(_ symbol: String, _ value: String, _ caption: String) -> some View {
        HStack(spacing: 8) {
            Image(systemName: symbol).foregroundStyle(Palette.blue)
            VStack(alignment: .leading) {
                Text(value).font(.caption.bold()).lineLimit(1).minimumScaleFactor(0.75)
                Text(caption).font(.caption2).foregroundStyle(.secondary)
            }
            Spacer(minLength: 0)
        }
        .padding(9)
        .background(.white.opacity(0.8), in: RoundedRectangle(cornerRadius: 11))
    }
}

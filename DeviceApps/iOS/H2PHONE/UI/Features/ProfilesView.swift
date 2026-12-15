import SwiftUI

struct ProfilesView: View {
    @EnvironmentObject private var store: H2Store
    @Binding var rollbackTarget: DeviceProfile?
    @State private var query = ""
    @State private var profilePendingDeletion: DeviceProfile?

    private var filtered: [DeviceProfile] {
        store.profiles
            .filter { query.isEmpty || $0.name.localizedCaseInsensitiveContains(query) || $0.model.localizedCaseInsensitiveContains(query) }
            .sorted { $0.createdAt > $1.createdAt }
    }

    var body: some View {
        List {
            if filtered.isEmpty {
                EmptyState(title: "Không tìm thấy Profile", symbol: "magnifyingglass")
                    .listRowBackground(Color.clear)
                    .listRowSeparator(.hidden)
            }
            ForEach(filtered) { profile in
                HStack(alignment: .top, spacing: 10) {
                    if profile.id != store.activeID {
                        Button { rollbackTarget = profile } label: { profileSummary(profile) }
                            .buttonStyle(.plain)
                            .accessibilityLabel("Quay lại \(profile.name)")
                    } else {
                        profileSummary(profile)
                    }
                    if profile.id != store.activeID && !profile.isOriginal {
                        Button { profilePendingDeletion = profile } label: {
                            Image(systemName: "trash.fill")
                                .font(.subheadline).foregroundStyle(.red)
                                .frame(width: 34, height: 34)
                                .background(Color.red.opacity(0.1), in: Circle())
                        }
                        .buttonStyle(.plain)
                        .accessibilityLabel("Xóa \(profile.name)")
                    }
                }
                .padding(16)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Color.white, in: RoundedRectangle(cornerRadius: 16, style: .continuous))
                .overlay {
                    RoundedRectangle(cornerRadius: 16, style: .continuous)
                        .stroke(profile.id == store.activeID ? Palette.blue : Palette.blue.opacity(0.10), lineWidth: profile.id == store.activeID ? 1.5 : 1)
                }
                .listRowInsets(EdgeInsets(top: 6, leading: 16, bottom: 6, trailing: 16))
                .listRowBackground(Color.clear)
                .listRowSeparator(.hidden)
            }
        }
        .listStyle(.plain)
        .scrollContentBackground(.hidden)
        .background(Palette.background)
        .navigationTitle("Lịch sử Profile")
        .navigationBarTitleDisplayMode(.inline)
        .searchable(text: $query, placement: .navigationBarDrawer(displayMode: .always), prompt: "Tên profile hoặc dòng máy")
        .alert(
            "Xóa Profile?",
            isPresented: Binding(
                get: { profilePendingDeletion != nil },
                set: { if !$0 { profilePendingDeletion = nil } }
            ),
            presenting: profilePendingDeletion
        ) { profile in
            Button("Hủy", role: .cancel) { profilePendingDeletion = nil }
            Button("Xóa", role: .destructive) {
                Task { await store.deleteProfile(profile) }
                profilePendingDeletion = nil
            }
        } message: { profile in
            Text("Profile \(profile.name) sẽ bị xóa khỏi lịch sử.")
        }
    }

    private func profileSummary(_ profile: DeviceProfile) -> some View {
        HStack(alignment: .top, spacing: 13) {
            PhoneGlyph()
            VStack(alignment: .leading, spacing: 7) {
                HStack {
                    Text(profile.name).font(.headline)
                    if profile.id == store.activeID { StatusBadge(text: "Đang dùng") }
                    if profile.isOriginal { Text("Máy gốc").font(.caption.bold()).foregroundStyle(Palette.blue) }
                }
                Text(profile.creationText).font(.caption).foregroundStyle(.secondary)
                if let local = profile.localization {
                    Text("\(local.country) · \(local.language) · \(local.locale) · \(local.currency) · \(local.zone)")
                        .font(.caption).foregroundStyle(.secondary)
                }
                Text("\(profile.model) • iOS \(profile.ios) • \(profile.displayCarrier)").font(.caption)
                ProfileBackupSummary(profile: profile)
            }
            Spacer(minLength: 0)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
        .contentShape(Rectangle())
    }
}

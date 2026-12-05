import SwiftUI

import ImageIO
import UIKit

enum AppFilter: String, CaseIterable { case all = "Tất cả", selected = "Đã chọn", fake = "Fake Info", backup = "Backup & Clear" }

struct AppsView: View {
    @EnvironmentObject private var store: H2Store
    @State private var query = ""
    @State private var filter: AppFilter = .all
    private let filterColumns = [GridItem(.flexible()), GridItem(.flexible())]
    private var filtered: [TargetApp] {
        store.apps.filter { app in
            let matches = query.isEmpty || app.name.localizedCaseInsensitiveContains(query) || app.id.localizedCaseInsensitiveContains(query)
            let matchesFilter: Bool
            switch filter { case .all: matchesFilter = true; case .selected: matchesFilter = app.isSelected; case .fake: matchesFilter = app.fakeInfo; case .backup: matchesFilter = app.backupData }
            return matches && matchesFilter
        }
    }
    
    private var discoveryLabel: some View {
        Label(store.discoveryMessage, systemImage: "info.circle")
            .font(.caption)
            .foregroundStyle(Palette.blue)
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(14)
            .background(Palette.pale, in: RoundedRectangle(cornerRadius: 14))
    }
    
    private var filterGrid: some View {
        LazyVGrid(columns: filterColumns, spacing: 8) {
            ForEach(AppFilter.allCases, id: \.self) { item in
                filterButton(item)
            }
        }
    }
    
    private func filterButton(_ item: AppFilter) -> some View {
        Button { filter = item } label: {
            Text("\(item.rawValue) (\(count(item)))")
                .font(.caption.bold())
                .frame(maxWidth: .infinity)
                .padding(.vertical, 10)
                .foregroundStyle(filter == item ? .white : Palette.ink)
                .background(filter == item ? Palette.blue : .white, in: RoundedRectangle(cornerRadius: 12))
        }.buttonStyle(.plain)
    }
    
    @ViewBuilder private var appList: some View {
        if filtered.isEmpty {
            EmptyState(title: "Không có ứng dụng phù hợp", symbol: "square.grid.2x2")
                .listRowBackground(Color.clear)
                .listRowSeparator(.hidden)
        }
        ForEach(filtered) { app in
            AppRow(
                app: app,
                isFakeInfoUpdating: store.updatingFakeInfoIDs.contains(app.id),
                isBackupUpdating: store.updatingBackupIDs.contains(app.id),
                isCalculatingDataSize: store.calculatingDataSizeIDs.contains(app.id),
                onFakeInfoChange: { store.setFakeInfo($0, for: app.id) },
                onBackupChange: { store.setBackupEnabled($0, for: app.id) }
            )
            .listRowInsets(EdgeInsets(top: 7, leading: 16, bottom: 7, trailing: 16))
            .listRowBackground(Color.clear)
            .listRowSeparator(.hidden)
        }
    }
    
    var body: some View {
        NavigationStack {
            List {
                discoveryLabel
                    .listRowInsets(EdgeInsets(top: 12, leading: 16, bottom: 7, trailing: 16))
                    .listRowBackground(Color.clear)
                    .listRowSeparator(.hidden)
                filterGrid
                    .listRowInsets(EdgeInsets(top: 7, leading: 16, bottom: 7, trailing: 16))
                    .listRowBackground(Color.clear)
                    .listRowSeparator(.hidden)
                appList
            }
                .listStyle(.plain)
                .scrollContentBackground(.hidden)
                .background(Palette.background)
                .navigationTitle("Ứng dụng áp dụng")
                .navigationBarTitleDisplayMode(.inline)
                .searchable(text: $query, prompt: "Tìm ứng dụng đã cài")
                .navigationBarItems(trailing: refreshButton)
                .task { await store.discoverIfNeeded() }
        }
    }

    private var refreshButton: some View {
        Button {
            Task { await store.discover() }
        } label: {
            Image(systemName: "arrow.clockwise")
        }
        .accessibilityLabel("Quét ứng dụng")
    }

    private func count(_ item: AppFilter) -> Int { switch item { case .all: return store.apps.count; case .selected: return store.apps.filter(\.isSelected).count; case .fake: return store.apps.filter(\.fakeInfo).count; case .backup: return store.apps.filter(\.backupData).count } }
}

struct AppRow: View {
    let app: TargetApp
    let isFakeInfoUpdating: Bool
    let isBackupUpdating: Bool
    let isCalculatingDataSize: Bool
    let onFakeInfoChange: (Bool) -> Void
    let onBackupChange: (Bool) -> Void
    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack(spacing: 12) {
                AppIconView(app: app)
                VStack(alignment: .leading, spacing: 4) {
                    Text(app.name).font(.headline).foregroundStyle(Palette.ink)
                    Text(app.id).font(.caption2).foregroundStyle(.secondary).lineLimit(1).minimumScaleFactor(0.75)
                    Label(dataSizeText, systemImage: "internaldrive")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                }
                Spacer(minLength: 4)
            }
            Divider().padding(.vertical, 12)
            AppSettingToggle(
                symbol: "iphone.gen3.radiowaves.left.and.right",
                title: "Fake Info",
                subtitle: "Áp dụng thông tin Profile cho app",
                isOn: Binding(get: { app.fakeInfo }, set: onFakeInfoChange),
                isUpdating: isFakeInfoUpdating
            )
            Divider().padding(.vertical, 10)
            AppSettingToggle(
                symbol: "externaldrive",
                title: "Backup & Clear",
                subtitle: app.backupEligible ? "Backup data rồi làm sạch khi Change" : "Ứng dụng này không đủ điều kiện backup",
                isOn: Binding(get: { app.backupData }, set: onBackupChange),
                isUpdating: isBackupUpdating
            )
                .disabled(!app.backupEligible)
        }
        .padding(16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Color.white, in: RoundedRectangle(cornerRadius: 16, style: .continuous))
        .overlay { RoundedRectangle(cornerRadius: 16, style: .continuous).stroke(Palette.blue.opacity(0.10), lineWidth: 1) }
    }

    private var dataSizeText: String {
        if !app.backupData { return "Dữ liệu: Chưa xác định" }
        if isCalculatingDataSize { return "Đang tính dung lượng…" }
        return "Dữ liệu: \(app.dataBytes?.h2Size ?? "Không thể xác định")"
    }
}

actor AppIconLoader {
    static let shared = AppIconLoader()

    private let iconCache: NSCache<NSString, UIImage> = {
        let cache = NSCache<NSString, UIImage>()
        cache.countLimit = 48
        cache.totalCostLimit = 4 * 1024 * 1024
        return cache
    }()

    func image(bundleID: String) async -> UIImage? {
        let cacheKey = bundleID as NSString
        if let cached = iconCache.object(forKey: cacheKey) { return cached }
        guard !Task.isCancelled, let data = await Self.iconData(bundleID: bundleID) else { return nil }
        guard let image = Self.decodeIcon(data) else { return nil }
        guard !Task.isCancelled else { return nil }
        let decodedByteCost = 108 * 108 * 4
        iconCache.setObject(image, forKey: cacheKey, cost: decodedByteCost)
        guard !Task.isCancelled else { return nil }
        return image
    }

    private static func iconData(bundleID: String) async -> Data? {
#if THEOS
        return await MainActor.run {
            H2InstalledAppService.iconPNGData(forBundleID: bundleID)
        }
#else
        return nil
#endif
    }

    private static func decodeIcon(_ data: Data) -> UIImage? {
        autoreleasepool {
            guard let source = CGImageSourceCreateWithData(data as CFData, nil) else { return nil }
            let options: [CFString: Any] = [
                kCGImageSourceCreateThumbnailFromImageAlways: true,
                kCGImageSourceCreateThumbnailWithTransform: true,
                kCGImageSourceShouldCacheImmediately: true,
                kCGImageSourceThumbnailMaxPixelSize: 108
            ]
            guard let thumbnail = CGImageSourceCreateThumbnailAtIndex(source, 0, options as CFDictionary) else { return nil }
            return UIImage(cgImage: thumbnail)
        }
    }
}

struct AppIconView: View {
    let app: TargetApp
    @State private var decodedIcon: UIImage?
    @State private var loadTask: Task<Void, Never>?

    var body: some View {
        Group {
            if let decodedIcon {
                Image(uiImage: decodedIcon).resizable().scaledToFill()
            } else {
                Image(systemName: app.symbol)
                    .resizable()
                    .scaledToFit()
                    .padding(13)
                    .foregroundStyle(.white)
                    .background(Palette.blue)
            }
        }
        .frame(width: 54, height: 54)
        .clipShape(RoundedRectangle(cornerRadius: 13, style: .continuous))
        .overlay { RoundedRectangle(cornerRadius: 13, style: .continuous).stroke(Color.black.opacity(0.06)) }
        .task(id: app.id) {
            loadTask?.cancel()
            let task = Task {
                decodedIcon = await AppIconLoader.shared.image(bundleID: app.id)
            }
            loadTask = task
            await task.value
        }
        .onDisappear {
            loadTask?.cancel()
            loadTask = nil
        }
    }
}

struct AppSettingToggle: View {
    let symbol: String
    let title: String
    let subtitle: String
    @Binding var isOn: Bool
    var isUpdating = false

    var body: some View {
        HStack(spacing: 10) {
            Image(systemName: symbol).foregroundStyle(Palette.blue).frame(width: 24)
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.subheadline.bold())
                Text(subtitle).font(.caption2).foregroundStyle(.secondary)
            }
            .layoutPriority(1)
            Spacer(minLength: 8)
            Group {
                if isUpdating {
                    ProgressView()
                        .controlSize(.small)
                        .frame(width: 51, height: 31)
                } else {
                    Toggle("", isOn: $isOn)
                        .labelsHidden()
                        .tint(Palette.blue)
                        .fixedSize(horizontal: true, vertical: false)
                }
            }
            .padding(.trailing, 2)
        }
    }
}

struct EmptyState: View {
    let title: String
    let symbol: String
    var body: some View { VStack(spacing: 10) { Image(systemName: symbol).font(.largeTitle).foregroundStyle(Palette.blue); Text(title).font(.headline).foregroundStyle(.secondary) }.frame(maxWidth: .infinity).padding(36) }
}

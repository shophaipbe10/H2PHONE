import Combine
import Foundation

@MainActor
final class H2Store: ObservableObject {
    @Published var profiles: [DeviceProfile]
    @Published var activeID: UUID
    @Published var apps: [TargetApp]
    @Published var generationSettings: ProfileGenerationSettings
    @Published var operation: OperationState = .idle
    @Published var discoveryMessage = "Chưa quét ứng dụng trên thiết bị"
    @Published private(set) var updatingFakeInfoIDs: Set<String> = []
    @Published private(set) var updatingBackupIDs: Set<String> = []
    @Published private(set) var calculatingDataSizeIDs: Set<String> = []

    private let deviceService: DeviceService
    private let settingsService: ProfileSettingsService
    private let historyService: ProfileHistoryService
    private let targetAppPreferencesService: TargetAppPreferencesService
    private var hasDiscoveredApps = false
    private var isDiscoveringApps = false
    private var fakeInfoUpdateTasks: [String: Task<Void, Never>] = [:]
    private var backupCooldownTasks: [String: Task<Void, Never>] = [:]
    private var dataSizeTasks: [String: Task<Void, Never>] = [:]
    private var appliedFakeInfo: [String: Bool] = [:]

    init(
        deviceService: DeviceService,
        settingsService: ProfileSettingsService = UserDefaultsProfileSettingsService(),
        historyService: ProfileHistoryService = UserDefaultsProfileHistoryService(),
        targetAppPreferencesService: TargetAppPreferencesService = UserDefaultsTargetAppPreferencesService(),
        profiles: [DeviceProfile] = [],
        apps: [TargetApp] = []
    ) {
        self.deviceService = deviceService
        self.settingsService = settingsService
        self.historyService = historyService
        self.targetAppPreferencesService = targetAppPreferencesService
        self.generationSettings = settingsService.load()
        if let saved = historyService.load(), !saved.profiles.isEmpty {
            self.profiles = saved.profiles
            self.activeID = saved.profiles.contains(where: { $0.id == saved.activeID }) ? saved.activeID : saved.profiles[0].id
        } else {
            self.profiles = profiles
            self.activeID = profiles.first?.id ?? UUID()
        }
        self.apps = apps
    }

    var active: DeviceProfile? { profiles.first { $0.id == activeID } }
    var selectedApps: [TargetApp] { apps.filter(\.isSelected) }
    var nextName: String { String(format: "Profile #%02d", (profiles.map(\.number).max() ?? -1) + 1) }

    func setFakeInfo(_ enabled: Bool, for bundleID: String) {
        guard let index = apps.firstIndex(where: { $0.id == bundleID }), apps[index].fakeInfo != enabled else { return }
        apps[index].fakeInfo = enabled
        guard let active else { return }
        if !active.isOriginal { updateActiveProfileAppIDs(active) }
        scheduleFakeInfoUpdate(enabled, bundleID: bundleID, activeID: active.id, applyToNative: !active.isOriginal)
    }

    func setBackupEnabled(_ enabled: Bool, for bundleID: String) {
        guard let index = apps.firstIndex(where: { $0.id == bundleID }), apps[index].backupEligible, apps[index].backupData != enabled else { return }
        apps[index].backupData = enabled
        targetAppPreferencesService.saveBackupBundleIDs(Set(apps.filter { $0.backupData && $0.backupEligible }.map(\.id)))
        if enabled {
            scheduleDataSizeLoad(for: bundleID)
        } else {
            dataSizeTasks[bundleID]?.cancel()
            dataSizeTasks[bundleID] = nil
            calculatingDataSizeIDs.remove(bundleID)
            apps[index].dataBytes = nil
        }
        backupCooldownTasks[bundleID]?.cancel()
        updatingBackupIDs.insert(bundleID)
        backupCooldownTasks[bundleID] = Task { [weak self] in
            do {
                try await Task.sleep(nanoseconds: 250_000_000)
                try Task.checkCancellation()
                self?.backupCooldownTasks[bundleID] = nil
                self?.updatingBackupIDs.remove(bundleID)
            } catch {
                return
            }
        }
    }

    func updateGenerationSettings(_ settings: ProfileGenerationSettings) {
        var normalized = settings
        normalized.normalizeRanges()
        generationSettings = normalized
        settingsService.save(normalized)
    }

    func applyActiveLocalization() {
        guard operation == .idle, updatingFakeInfoIDs.isEmpty,
              let index = profiles.firstIndex(where: { $0.id == activeID }),
              !profiles[index].isOriginal, let generated = profiles[index].generatedProfile else { return }
        let previous = profiles[index]
        let selection = generationSettings.localization ?? ProfileLocalization()
        guard let preset = selection.countryPreset, previous.localization != selection else { return }
        var updated = previous
        updated.localization = selection
        updated.carrier = preset.network.carrier
        updated.region = generated.activationPayload(selection)["country"] as? String ?? previous.region
        do {
            try DeviceProfileActivator.activate(updated)
            profiles[index] = updated
            persistHistory()
            operation = .success("Đã áp dụng vùng \(selection.country) cho \(updated.name). Mở lại ứng dụng nếu chưa thấy thay đổi.")
        } catch {
            // Native activation may have written the configuration before runtime publication failed.
            let message = H2Message.from(error)
            do {
                try DeviceProfileActivator.activate(previous)
                operation = .error(message)
            } catch {
                operation = .error("\(message) Không thể áp dụng lại vùng cũ. \(H2Message.from(error))")
            }
        }
    }

    func discover() async {
        guard !isDiscoveringApps else { return }
        isDiscoveringApps = true
        defer { isDiscoveringApps = false }
        discoveryMessage = "Đang quét ứng dụng trên thiết bị…"
        do {
            var discoveredApps = try await deviceService.discoveredApps()
            let savedBackupBundleIDs = targetAppPreferencesService.loadBackupBundleIDs()
            for index in discoveredApps.indices where discoveredApps[index].backupEligible && savedBackupBundleIDs.contains(discoveredApps[index].id) {
                discoveredApps[index].backupData = true
            }
            apps = discoveredApps
            cancelPendingFakeInfoUpdates()
            cancelBackupCooldowns()
            appliedFakeInfo = Dictionary(uniqueKeysWithValues: discoveredApps.map { ($0.id, $0.fakeInfo) })
            dataSizeTasks.values.forEach { $0.cancel() }
            dataSizeTasks.removeAll()
            calculatingDataSizeIDs.removeAll()
            for app in discoveredApps where app.backupData { scheduleDataSizeLoad(for: app.id) }
            hasDiscoveredApps = true
            discoveryMessage = apps.isEmpty
                ? "Không tìm thấy ứng dụng có thể truy cập"
                : "Đã phát hiện \(apps.count) ứng dụng trên thiết bị"
        } catch {
            discoveryMessage = H2Message.from(error)
        }
    }

    func discoverIfNeeded() async {
        guard !hasDiscoveredApps else { return }
        await discover()
    }

    func deleteProfile(_ profile: DeviceProfile) async {
        guard !isOperationInProgress else { return }
        guard profile.id != activeID, !profile.isOriginal else { return }
        operation = .loading("Đang xóa backup…")
        do {
            try await deviceService.deleteBackup(for: profile)
            profiles.removeAll { $0.id == profile.id }
            persistHistory()
            operation = .success("Đã xóa \(profile.name) và data backup")
        } catch { operation = .error(H2Message.from(error)) }
    }

    func change(name: String) async -> Bool {
        guard !isOperationInProgress else { return false }
        cancelPendingFakeInfoUpdates()
        operation = .loading("Đang thực hiện Change…")
        guard let currentProfile = active else {
            operation = .error("Không tìm thấy profile đang dùng.")
            return false
        }
        do {
            let localization = generationSettings.localization ?? ProfileLocalization()
            let result = try await deviceService.change(
                to: name,
                currentProfile: currentProfile,
                apps: selectedApps,
                settings: generationSettings,
                progress: { [weak self] message in self?.operation = .loading(message) }
            )
            if let index = profiles.firstIndex(where: { $0.id == currentProfile.id }) {
                profiles[index].backedUpApps = result.departedProfileBackups
            }
            var created = result.profile
            created.localization = localization
            profiles.insert(created, at: 0)
            activeID = result.profile.id
            persistHistory()
            operation = .success("Đã áp dụng \(result.profile.name)")
            return true
        } catch {
            operation = .unavailable(H2Message.from(error))
            return false
        }
    }

    func restore(_ profile: DeviceProfile, backupCurrent: Bool) async -> Bool {
        guard !isOperationInProgress else { return false }
        cancelPendingFakeInfoUpdates()
        operation = .loading("Đang khôi phục…")
        guard let currentProfile = active, currentProfile.id != profile.id else {
            operation = .error("Profile này đang được sử dụng.")
            return false
        }
        do {
            let backups = try await deviceService.restore(
                profile,
                currentProfile: currentProfile,
                apps: selectedApps,
                backupCurrent: backupCurrent,
                progress: { [weak self] message in self?.operation = .loading(message) }
            )
            if let index = profiles.firstIndex(where: { $0.id == currentProfile.id }) {
                profiles[index].backedUpApps = backups
            }
            activeID = profile.id
            var restoredSettings = generationSettings
            restoredSettings.localization = profile.localization
            updateGenerationSettings(restoredSettings)
            persistHistory()
            operation = .success("Đã khôi phục \(profile.name)")
            return true
        } catch {
            operation = .unavailable(H2Message.from(error))
            return false
        }
    }

    private func persistHistory() {
        historyService.save(StoredProfileHistory(profiles: profiles, activeID: activeID))
    }

    private func scheduleFakeInfoUpdate(_ enabled: Bool, bundleID: String, activeID expectedActiveID: UUID, applyToNative: Bool) {
        fakeInfoUpdateTasks[bundleID]?.cancel()
        updatingFakeInfoIDs.insert(bundleID)
        fakeInfoUpdateTasks[bundleID] = Task { [weak self] in
            do {
                try await Task.sleep(nanoseconds: 250_000_000)
                try Task.checkCancellation()
                guard let self else { return }
                guard self.activeID == expectedActiveID,
                      self.apps.first(where: { $0.id == bundleID })?.fakeInfo == enabled else {
                    self.fakeInfoUpdateTasks[bundleID] = nil
                    self.updatingFakeInfoIDs.remove(bundleID)
                    return
                }
                guard applyToNative else {
                    self.fakeInfoUpdateTasks[bundleID] = nil
                    self.updatingFakeInfoIDs.remove(bundleID)
                    return
                }
                try self.deviceService.setFakeInfo(enabled: enabled, bundleID: bundleID)
                self.appliedFakeInfo[bundleID] = enabled
                self.fakeInfoUpdateTasks[bundleID] = nil
                self.updatingFakeInfoIDs.remove(bundleID)
            } catch is CancellationError {
                return
            } catch {
                guard let self else { return }
                let fallback = self.appliedFakeInfo[bundleID] ?? !enabled
                if let index = self.apps.firstIndex(where: { $0.id == bundleID }), self.apps[index].fakeInfo == enabled {
                    self.apps[index].fakeInfo = fallback
                    if let active = self.active, !active.isOriginal { self.updateActiveProfileAppIDs(active) }
                }
                self.fakeInfoUpdateTasks[bundleID] = nil
                self.updatingFakeInfoIDs.remove(bundleID)
                self.operation = .error(H2Message.from(error))
            }
        }
    }

    private func updateActiveProfileAppIDs(_ active: DeviceProfile) {
        guard let profileIndex = profiles.firstIndex(where: { $0.id == activeID }) else { return }
        profiles[profileIndex] = DeviceProfile(
            id: active.id,
            number: active.number,
            createdAt: active.createdAt,
            model: active.model,
            ios: active.ios,
            carrier: active.carrier,
            region: active.region,
            uptime: active.uptime,
            backedUpApps: active.backedUpApps,
            isOriginal: active.isOriginal,
            generatedProfile: active.generatedProfile,
            enabledAppIDs: apps.filter(\.fakeInfo).map(\.id).sorted()
        )
        profiles[profileIndex].localization = active.localization
        persistHistory()
    }

    private func cancelPendingFakeInfoUpdates() {
        fakeInfoUpdateTasks.values.forEach { $0.cancel() }
        fakeInfoUpdateTasks.removeAll()
        updatingFakeInfoIDs.removeAll()
    }

    private func cancelBackupCooldowns() {
        backupCooldownTasks.values.forEach { $0.cancel() }
        backupCooldownTasks.removeAll()
        updatingBackupIDs.removeAll()
    }

    private func scheduleDataSizeLoad(for bundleID: String) {
        guard dataSizeTasks[bundleID] == nil else { return }
        calculatingDataSizeIDs.insert(bundleID)
        dataSizeTasks[bundleID] = Task { [weak self] in
            guard let self else { return }
            let bytes = await self.deviceService.dataSize(for: bundleID)
            guard !Task.isCancelled else { return }
            if let index = self.apps.firstIndex(where: { $0.id == bundleID }), self.apps[index].backupData {
                self.apps[index].dataBytes = bytes
            }
            self.calculatingDataSizeIDs.remove(bundleID)
            self.dataSizeTasks[bundleID] = nil
        }
    }

    private var isOperationInProgress: Bool {
        if case .loading = operation { return true }
        return false
    }
}

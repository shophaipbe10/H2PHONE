import Foundation

protocol TargetAppPreferencesService {
    func loadBackupBundleIDs() -> Set<String>
    func saveBackupBundleIDs(_ bundleIDs: Set<String>)
}

struct UserDefaultsTargetAppPreferencesService: TargetAppPreferencesService {
    private let defaults: UserDefaults
    private let key = "h2phone.backup-bundle-ids.v1"

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
    }

    func loadBackupBundleIDs() -> Set<String> {
        Set(defaults.stringArray(forKey: key) ?? [])
    }

    func saveBackupBundleIDs(_ bundleIDs: Set<String>) {
        defaults.set(bundleIDs.sorted(), forKey: key)
    }
}

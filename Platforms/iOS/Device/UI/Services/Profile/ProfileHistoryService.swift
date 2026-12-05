import Foundation

struct StoredProfileHistory: Codable {
    let profiles: [DeviceProfile]
    let activeID: UUID
}

protocol ProfileHistoryService {
    func load() -> StoredProfileHistory?
    func save(_ history: StoredProfileHistory)
}

struct UserDefaultsProfileHistoryService: ProfileHistoryService {
    private let defaults: UserDefaults
    private let key = "h2phone.profile-history.v1"

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
    }

    func load() -> StoredProfileHistory? {
        guard let data = defaults.data(forKey: key) else { return nil }
        return try? JSONDecoder().decode(StoredProfileHistory.self, from: data)
    }

    func save(_ history: StoredProfileHistory) {
        guard let data = try? JSONEncoder().encode(history) else { return }
        defaults.set(data, forKey: key)
    }
}

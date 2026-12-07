import Foundation

enum ProxyKind: String, CaseIterable, Codable, Identifiable {
    case http
    case socks5
    var id: String { rawValue }
    var title: String { self == .http ? "HTTP / HTTPS" : "SOCKS5" }
}

struct ProxySettings: Equatable {
    var enabled = false
    var kind: ProxyKind = .http
    var host = ""
    var port = ""
    var username = ""
    var password = ""

    var propertyList: [String: Any] {
        ["schema": 1, "enabled": enabled, "allApps": false, "systemWiFi": true, "type": kind.rawValue,
         "host": host.trimmingCharacters(in: .whitespacesAndNewlines), "port": Int(port) ?? 0,
         "username": username, "password": password, "bundleIDs": []]
    }

    init() {}
    init(propertyList value: [AnyHashable: Any]) {
        enabled = (value["enabled"] as? NSNumber)?.boolValue ?? false
        kind = ProxyKind(rawValue: value["type"] as? String ?? "") ?? .http
        host = value["host"] as? String ?? ""
        port = (value["port"] as? NSNumber).map { String($0.intValue) } ?? ""
        username = value["username"] as? String ?? ""
        password = value["password"] as? String ?? ""
    }
}

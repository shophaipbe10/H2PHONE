import Foundation

struct DeviceCompatibility: Equatable {
    let minimumIOS: String
    let maximumIOS: String
}

enum ProfileCapabilityGroup: String, CaseIterable, Identifiable {
    case device = "Thiết bị & phần cứng"
    case operatingSystem = "iOS & kernel"
    case identifiers = "Định danh thiết bị"
    case batteryAndSystem = "Pin & trạng thái hệ thống"
    case network = "Nhà mạng & Wi‑Fi"
    case location = "Vị trí"
    case locale = "Ngôn ngữ, vùng & múi giờ"
    case sensors = "Cảm biến"
    case webFingerprint = "Web fingerprint"
    var id: String { rawValue }
}

enum ProfileRandomField: String, Codable, CaseIterable, Identifiable {
    case deviceName, deviceModel, iosVersion, idfv, idfa, imei, imei2, batteryLevel, timeZone, wifi, location, webGL
    case memory, processor, storage, screen, touchPoints, kernelBuild, userAgent
    case batteryState, uptime, thermalState, lowPowerMode, carrier, radioAccess, locationMetadata
    case locale, preferredLanguages, accelerometer, gyroscope, deviceMotion
    case browserNavigator, webScreen, canvas, audio, fonts, mediaCodecs, permissions, mediaDevices

    var id: String { rawValue }
    var group: ProfileCapabilityGroup {
        switch self {
        case .deviceName, .deviceModel, .memory, .processor, .storage, .screen, .touchPoints: return .device
        case .iosVersion, .kernelBuild, .userAgent: return .operatingSystem
        case .idfv, .idfa, .imei, .imei2: return .identifiers
        case .batteryLevel, .batteryState, .uptime, .thermalState, .lowPowerMode: return .batteryAndSystem
        case .carrier, .radioAccess, .wifi: return .network
        case .location, .locationMetadata: return .location
        case .locale, .preferredLanguages, .timeZone: return .locale
        case .accelerometer, .gyroscope, .deviceMotion: return .sensors
        case .browserNavigator, .webScreen, .canvas, .audio, .fonts, .webGL, .mediaCodecs, .permissions, .mediaDevices: return .webFingerprint
        }
    }
    var title: String {
        switch self {
        case .deviceName: return "Tên thiết bị"
        case .deviceModel: return "Model, ProductType & Board"
        case .iosVersion: return "Phiên bản iOS"
        case .idfv: return "IDFV / UUID"
        case .idfa: return "IDFA"
        case .imei: return "IMEI"
        case .imei2: return "IMEI2"
        case .batteryLevel: return "Mức pin"
        case .timeZone: return "Múi giờ"
        case .wifi: return "Wi‑Fi SSID & BSSID"
        case .location: return "Tọa độ latitude & longitude"
        case .webGL: return "WebGL vendor & renderer"
        case .memory: return "Dung lượng RAM"
        case .processor: return "Số lõi CPU"
        case .storage: return "Bộ nhớ tổng & còn trống"
        case .screen: return "Kích thước & scale màn hình"
        case .touchPoints: return "Số điểm chạm"
        case .kernelBuild: return "Build & Darwin kernel"
        case .userAgent: return "User-Agent"
        case .batteryState: return "Trạng thái pin"
        case .uptime: return "Uptime & thời điểm boot"
        case .thermalState: return "Trạng thái nhiệt"
        case .lowPowerMode: return "Low Power Mode"
        case .carrier: return "Nhà mạng, MCC, MNC & quốc gia"
        case .radioAccess: return "Công nghệ sóng di động"
        case .locationMetadata: return "Độ cao, độ chính xác, tốc độ & hướng"
        case .locale: return "Locale / vùng"
        case .preferredLanguages: return "Ngôn ngữ ưu tiên"
        case .accelerometer: return "Gia tốc kế"
        case .gyroscope: return "Con quay hồi chuyển"
        case .deviceMotion: return "Gravity & Device Motion"
        case .browserNavigator: return "Navigator platform, vendor & language"
        case .webScreen: return "Screen & devicePixelRatio trên web"
        case .canvas: return "Canvas fingerprint"
        case .audio: return "Audio fingerprint"
        case .fonts: return "Font fingerprint"
        case .mediaCodecs: return "Codec & Media Capabilities"
        case .permissions: return "Permissions fingerprint"
        case .mediaDevices: return "Danh sách media devices"
        }
    }
    var isConfigurable: Bool {
        switch self {
        case .deviceName, .deviceModel, .iosVersion, .idfv, .idfa, .imei, .imei2, .batteryLevel,
             .memory, .processor, .storage, .screen, .touchPoints, .kernelBuild, .userAgent,
             .uptime, .carrier, .wifi, .location, .webGL: return true
        default: return false
        }
    }
    var example: String {
        switch self {
        case .deviceName: return "iPhone của Hải"
        case .deviceModel: return "iPhone 15 Pro - iPhone16,1"
        case .iosVersion: return "iOS 17.6 - 21G80"
        case .idfv: return "A1B2C3D4-E5F6-4789-ABCD-0123456789EF"
        case .idfa: return "6F9619FF-8B86-D011-B42D-00C04FC964FF"
        case .imei: return "356938035643809"
        case .imei2: return "356938035643817"
        case .batteryLevel: return "76%"
        case .timeZone: return "Asia/Ho_Chi_Minh"
        case .wifi: return "Home Wi‑Fi - A4:5E:60:1C:7B:92"
        case .location: return "10.7769, 106.7009"
        case .webGL: return "Apple GPU - Metal"
        case .memory: return "8 GB"
        case .processor: return "6 lõi CPU"
        case .storage: return "128 GB - trống 72 GB"
        case .screen: return "393 × 852 - 3x"
        case .touchPoints: return "5 điểm chạm"
        case .kernelBuild: return "Darwin 23.6.0"
        case .userAgent: return "Mobile Safari - iOS 17.6"
        case .batteryState: return "Đang sử dụng pin"
        case .uptime: return "2 ngày 4 giờ"
        case .thermalState: return "Nominal"
        case .lowPowerMode: return "Tắt"
        case .carrier: return "Viettel - 452/04 - VN"
        case .radioAccess: return "5G NR"
        case .locationMetadata: return "cao 8 m - chính xác 12 m"
        case .locale: return "vi_VN"
        case .preferredLanguages: return "vi-VN, en-US"
        case .accelerometer: return "x 0.01 - y −0.02 - z 0.98"
        case .gyroscope: return "x 0.002 - y 0.004 - z 0.001"
        case .deviceMotion: return "gravity 0.00, 0.01, −1.00"
        case .browserNavigator: return "Platform, vendor & language từ WebKit"
        case .webScreen: return "393 × 852 - DPR 3"
        case .canvas: return "Dữ liệu Canvas WebKit gốc"
        case .audio: return "Dữ liệu Audio WebKit gốc"
        case .fonts: return "Font thực tế trên WebKit"
        case .mediaCodecs: return "Codec thực tế trên WebKit"
        case .permissions: return "camera: prompt"
        case .mediaDevices: return "1 camera - 1 microphone"
        }
    }
    static let defaultEnabled = Set(allCases.filter(\.isConfigurable))
        .union([.locale, .preferredLanguages, .timeZone])
}

struct ProfileLocalization: Codable, Hashable, Sendable {
    struct Preset {
        let country, language, locale, zone, format, currency: String
        let location: (city: String, latitude: Double, longitude: Double)
        let network: (carrier: String, mcc: String, mnc: String, ssid: String)
        init(_ country: String, _ language: String, _ locale: String, _ zone: String, _ format: String, _ currency: String, network: (String, String, String, String), location: (String, Double, Double)) {
            self.country = country
            self.language = language
            self.locale = locale
            self.zone = zone
            self.format = format
            self.currency = currency
            self.network = network
            self.location = location
        }
    }

    static let presets = [
        Preset("Việt Nam", "vi", "vi-VN", "Asia/Ho_Chi_Minh", "dd/MM/yyyy HH:mm", "VND", network: ("Viettel", "452", "04", "Viettel"), location: ("Hà Nội", 21.0285, 105.8542)),
        Preset("Hoa Kỳ", "en", "en-US", "America/New_York", "MM/dd/yyyy h:mm a", "USD", network: ("T-Mobile", "310", "260", "TMobileHome"), location: ("New York", 40.7128, -74.0060)),
        Preset("Anh", "en", "en-GB", "Europe/London", "dd/MM/yyyy HH:mm", "GBP", network: ("Vodafone", "234", "15", "VodafoneUK"), location: ("London", 51.5074, -0.1278)),
        Preset("Nhật Bản", "ja", "ja-JP", "Asia/Tokyo", "yyyy/MM/dd HH:mm", "JPY", network: ("NTT DOCOMO", "440", "10", "docomo"), location: ("Tokyo", 35.6812, 139.7671)),
        Preset("Singapore", "en", "en-SG", "Asia/Singapore", "dd/MM/yyyy h:mm a", "SGD", network: ("Singtel", "525", "01", "Singtel"), location: ("Singapore", 1.2903, 103.8519)),
        Preset("Hàn Quốc", "ko", "ko-KR", "Asia/Seoul", "yyyy.MM.dd HH:mm", "KRW", network: ("SK Telecom", "450", "05", "SK_WiFi"), location: ("Seoul", 37.5665, 126.9780)),
        Preset("Đài Loan", "zh-Hant", "zh-Hant-TW", "Asia/Taipei", "yyyy/MM/dd HH:mm", "TWD", network: ("Chunghwa Telecom", "466", "92", "HiNet"), location: ("Đài Bắc", 25.0330, 121.5654)),
        Preset("Hồng Kông", "zh-Hant", "zh-Hant-HK", "Asia/Hong_Kong", "dd/MM/yyyy HH:mm", "HKD", network: ("SmarTone", "454", "06", "SmarTone"), location: ("Hồng Kông", 22.3193, 114.1694)),
        Preset("Thái Lan", "th", "th-TH", "Asia/Bangkok", "dd/MM/yyyy HH:mm", "THB", network: ("AIS", "520", "01", "AIS_Fibre"), location: ("Bangkok", 13.7563, 100.5018)),
        Preset("UAE (Dubai)", "ar", "ar-AE", "Asia/Dubai", "dd/MM/yyyy h:mm a", "AED", network: ("Etisalat", "424", "02", "eLife"), location: ("Dubai", 25.2048, 55.2708)),
        Preset("Ả Rập Xê Út", "ar", "ar-SA", "Asia/Riyadh", "dd/MM/yyyy h:mm a", "SAR", network: ("stc", "420", "01", "STC"), location: ("Riyadh", 24.7136, 46.6753)),
        Preset("Pháp", "fr", "fr-FR", "Europe/Paris", "dd/MM/yyyy HH:mm", "EUR", network: ("Orange", "208", "01", "Livebox"), location: ("Paris", 48.8566, 2.3522)),
        Preset("Đức", "de", "de-DE", "Europe/Berlin", "dd.MM.yyyy HH:mm", "EUR", network: ("Telekom", "262", "01", "Speedport"), location: ("Berlin", 52.5200, 13.4050))
    ]
    var automatic = true
    var countryPreset: Preset? { Self.presets.first { $0.country == country } }
    var country, language, locale, zone, format, currency: String

    init(_ preset: Preset = ProfileLocalization.presets[0]) {
        country = preset.country
        language = preset.language
        locale = preset.locale
        zone = preset.zone
        format = preset.format
        currency = preset.currency
    }

    func dateText(_ date: Date) -> String {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: locale)
        formatter.timeZone = TimeZone(identifier: zone)
        formatter.dateFormat = format
        return formatter.string(from: date)
    }
}

struct ProfileGenerationSettings: Codable, Equatable {
    var localization: ProfileLocalization?
    static let legacyModelOptions = [
        "iPhone XS", "iPhone XS Max", "iPhone 11", "iPhone 11 Pro", "iPhone 11 Pro Max",
        "iPhone 12", "iPhone 12 Pro", "iPhone 12 Pro Max", "iPhone 13", "iPhone 13 Pro",
        "iPhone 13 Pro Max", "iPhone 14", "iPhone 14 Pro", "iPhone 14 Pro Max", "iPhone 15",
        "iPhone 15 Pro", "iPhone 15 Pro Max", "iPhone 16", "iPhone 16 Pro", "iPhone 16 Pro Max"
    ]
    static let legacyIOSOptions = ["16.0", "16.1", "16.2", "16.3", "16.4", "16.5", "16.6", "17.0", "17.1", "17.2", "17.3", "17.4", "17.5", "17.6", "18.0", "18.1"]
    static let modelOptions = [
        "iPhone 7", "iPhone 7 Plus", "iPhone 8", "iPhone 8 Plus", "iPhone X",
        "iPhone XS", "iPhone XS Max", "iPhone XR", "iPhone 11", "iPhone 11 Pro", "iPhone 11 Pro Max",
        "iPhone SE (2nd generation)", "iPhone 12 mini", "iPhone 12", "iPhone 12 Pro", "iPhone 12 Pro Max",
        "iPhone 13 mini", "iPhone 13", "iPhone 13 Pro", "iPhone 13 Pro Max", "iPhone SE (3rd generation)",
        "iPhone 14", "iPhone 14 Plus", "iPhone 14 Pro", "iPhone 14 Pro Max",
        "iPhone 15", "iPhone 15 Plus", "iPhone 15 Pro", "iPhone 15 Pro Max",
        "iPhone 16e", "iPhone 16", "iPhone 16 Plus", "iPhone 16 Pro", "iPhone 16 Pro Max",
        "iPhone 17e", "iPhone 17", "iPhone Air", "iPhone 17 Pro", "iPhone 17 Pro Max",
        "iPhone 18 Pro", "iPhone 18 Pro Max"
    ]
    static let v2IOSOptions = [
        "10.0", "10.1", "10.2", "10.3", "11.0", "11.1", "11.2", "11.3", "11.4",
        "12.0", "12.1", "12.2", "12.3", "12.4", "12.5", "13.0", "13.1", "13.2", "13.3", "13.4", "13.5", "13.6", "13.7",
        "14.0", "14.1", "14.2", "14.3", "14.4", "14.5", "14.6", "14.7", "14.8",
        "15.0", "15.1", "15.2", "15.3", "15.4", "15.5", "15.6", "15.7", "15.8",
        "16.0", "16.1", "16.2", "16.3", "16.4", "16.5", "16.6", "16.7",
        "17.0", "17.1", "17.2", "17.3", "17.4", "17.5", "17.6", "17.7",
        "18.0", "18.1", "18.2", "18.3", "18.4", "18.5", "18.6", "18.7",
        "26.0", "26.1", "26.2", "26.3", "26.4", "26.5"
    ]
    static let iosOptions: [String] = {
        let catalogVersions = Set(DeviceCatalog.bundled.devices.flatMap(\.firmwares).map(\.version))
            .filter { value in
                let parts = value.split(separator: ".")
                return !parts.isEmpty && parts.allSatisfy { Int($0) != nil } && (Int(parts[0]) ?? 0) >= 10
            }
            .sorted { compareVersion($0, $1) < 0 }
        return catalogVersions.isEmpty ? v2IOSOptions : catalogVersions
    }()

    var randomizeModel = true
    var randomizeIOS = true
    var randomizeCarrier = true
    var randomizeRegion = true
    var randomizeLocaleAndTimeZone = true
    var modelMinimumIndex = 0
    var modelMaximumIndex = ProfileGenerationSettings.modelOptions.count - 1
    var iosMinimumIndex = 0
    var iosMaximumIndex = ProfileGenerationSettings.iosOptions.count - 1
    var catalogVersion: Int? = 3
    var enabledFields: Set<ProfileRandomField>? = ProfileRandomField.defaultEnabled

    mutating func migrateCatalogIfNeeded() {
        if enabledFields == nil {
            var migrated = ProfileRandomField.defaultEnabled
            if randomizeModel { migrated.insert(.deviceModel) } else { migrated.remove(.deviceModel) }
            if randomizeIOS { migrated.insert(.iosVersion) } else { migrated.remove(.iosVersion) }
            if randomizeCarrier { migrated.insert(.carrier) } else { migrated.remove(.carrier) }
            if randomizeRegion { migrated.insert(.location) } else { migrated.remove(.location) }
            enabledFields = migrated
        }
        guard catalogVersion != 3 else { return }
        let previousModels = catalogVersion == 2 ? Self.modelOptions : Self.legacyModelOptions
        let previousIOS = catalogVersion == 2 ? Self.v2IOSOptions : Self.legacyIOSOptions
        let oldMinimumModel = previousModels.indices.contains(modelMinimumIndex) ? previousModels[modelMinimumIndex] : previousModels.first!
        let oldMaximumModel = previousModels.indices.contains(modelMaximumIndex) ? previousModels[modelMaximumIndex] : previousModels.last!
        let oldMinimumIOS = previousIOS.indices.contains(iosMinimumIndex) ? previousIOS[iosMinimumIndex] : previousIOS.first!
        let oldMaximumIOS = previousIOS.indices.contains(iosMaximumIndex) ? previousIOS[iosMaximumIndex] : previousIOS.last!
        modelMinimumIndex = Self.modelOptions.firstIndex(of: oldMinimumModel) ?? 0
        modelMaximumIndex = Self.modelOptions.firstIndex(of: oldMaximumModel) ?? Self.modelOptions.count - 1
        iosMinimumIndex = Self.iosOptions.firstIndex(of: oldMinimumIOS) ?? 0
        iosMaximumIndex = Self.iosOptions.firstIndex(of: oldMaximumIOS) ?? Self.iosOptions.count - 1
        catalogVersion = 3
        normalizeRanges()
    }

    mutating func normalizeRanges() {
        modelMinimumIndex = min(max(modelMinimumIndex, 0), Self.modelOptions.count - 1)
        modelMaximumIndex = min(max(modelMaximumIndex, modelMinimumIndex), Self.modelOptions.count - 1)
        iosMinimumIndex = min(max(iosMinimumIndex, 0), Self.iosOptions.count - 1)
        iosMaximumIndex = min(max(iosMaximumIndex, iosMinimumIndex), Self.iosOptions.count - 1)
    }

    mutating func setModelMinimum(_ value: Int) { modelMinimumIndex = value; modelMaximumIndex = max(modelMaximumIndex, value); normalizeRanges() }
    mutating func setModelMaximum(_ value: Int) { modelMaximumIndex = value; modelMinimumIndex = min(modelMinimumIndex, value); normalizeRanges() }
    mutating func setIOSMinimum(_ value: Int) { iosMinimumIndex = value; iosMaximumIndex = max(iosMaximumIndex, value); normalizeRanges() }
    mutating func setIOSMaximum(_ value: Int) { iosMaximumIndex = value; iosMinimumIndex = min(iosMinimumIndex, value); normalizeRanges() }

    var enabledFieldNames: [String] {
        ProfileRandomField.allCases.filter(isEnabled).map(\.title)
    }
    func isEnabled(_ field: ProfileRandomField) -> Bool { (enabledFields ?? ProfileRandomField.defaultEnabled).contains(field) }
    mutating func setEnabled(_ enabled: Bool, for field: ProfileRandomField) {
        var values = enabledFields ?? ProfileRandomField.defaultEnabled
        if enabled { values.insert(field) } else { values.remove(field) }
        enabledFields = values
        if field == .deviceModel { randomizeModel = enabled }
        if field == .iosVersion { randomizeIOS = enabled }
        if field == .carrier { randomizeCarrier = enabled }
        if field == .location { randomizeRegion = enabled }
        if [.locale, .preferredLanguages, .timeZone].contains(field) { randomizeLocaleAndTimeZone = enabled }
    }
    var modelRangeText: String { "\(Self.modelOptions[modelMinimumIndex]) → \(Self.modelOptions[modelMaximumIndex])" }
    var iosRangeText: String { "iOS \(Self.iosOptions[iosMinimumIndex]) → iOS \(Self.iosOptions[iosMaximumIndex])" }

    static func compatibility(for model: String) -> DeviceCompatibility {
        if ["iPhone 7", "iPhone 7 Plus"].contains(model) { return .init(minimumIOS: "10.0", maximumIOS: "15.8") }
        if ["iPhone 8", "iPhone 8 Plus", "iPhone X"].contains(model) { return .init(minimumIOS: "11.0", maximumIOS: "16.7") }
        if ["iPhone XS", "iPhone XS Max", "iPhone XR"].contains(model) { return .init(minimumIOS: "12.0", maximumIOS: "18.7") }
        if model.contains("iPhone 11") { return .init(minimumIOS: "13.0", maximumIOS: "26.5") }
        if model == "iPhone SE (2nd generation)" { return .init(minimumIOS: "13.4", maximumIOS: "26.5") }
        if model.contains("iPhone 12") { return .init(minimumIOS: "14.1", maximumIOS: "26.5") }
        if model.contains("iPhone 13") { return .init(minimumIOS: "15.0", maximumIOS: "26.5") }
        if model == "iPhone SE (3rd generation)" { return .init(minimumIOS: "15.4", maximumIOS: "26.5") }
        if model.contains("iPhone 14") { return .init(minimumIOS: "16.0", maximumIOS: "26.5") }
        if model.contains("iPhone 15") { return .init(minimumIOS: "17.0", maximumIOS: "26.5") }
        if model.contains("iPhone 16") { return .init(minimumIOS: "18.0", maximumIOS: "26.5") }
        return .init(minimumIOS: "26.0", maximumIOS: "26.5")
    }

    static func compatibleIOSOptions(for model: String) -> [String] {
        let bounds = compatibility(for: model)
        return iosOptions.filter {
            compareVersion($0, bounds.minimumIOS) >= 0 && compareMajorMinor($0, bounds.maximumIOS) <= 0
        }
    }

    private static func versionComponents(_ value: String) -> [Int] {
        value.split(separator: ".").map { Int($0) ?? 0 }
    }

    private static func compareVersion(_ left: String, _ right: String) -> Int {
        let lhs = versionComponents(left)
        let rhs = versionComponents(right)
        for index in 0..<max(lhs.count, rhs.count) {
            let leftValue = index < lhs.count ? lhs[index] : 0
            let rightValue = index < rhs.count ? rhs[index] : 0
            if leftValue != rightValue { return leftValue < rightValue ? -1 : 1 }
        }
        return 0
    }

    private static func compareMajorMinor(_ left: String, _ right: String) -> Int {
        let lhs = Array(versionComponents(left).prefix(2))
        let rhs = Array(versionComponents(right).prefix(2))
        for index in 0..<2 {
            let leftValue = index < lhs.count ? lhs[index] : 0
            let rightValue = index < rhs.count ? rhs[index] : 0
            if leftValue != rightValue { return leftValue < rightValue ? -1 : 1 }
        }
        return 0
    }
}


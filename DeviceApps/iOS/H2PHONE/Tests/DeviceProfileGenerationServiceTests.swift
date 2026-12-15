import Foundation

@main
enum DeviceProfileGenerationServiceTests {
    static func main() throws {
        let firmware = DeviceFirmware(version: "15.8", build: "19H370", darwin: "21.6.0")
        let catalog = DeviceCatalogDocument(schemaVersion: 1, source: "fixture", devices: [
            DeviceCatalogEntry(identifier: "iPhone9,1", name: "iPhone 7", boards: ["D10AP"], models: ["A1660"], released: "2016-09-16", firmwares: [firmware]),
            DeviceCatalogEntry(identifier: "iPhone15,3", name: "iPhone 14 Pro Max", boards: ["D74AP"], models: ["A2894"], released: "2022-09-16", firmwares: [DeviceFirmware(version: "16.0", build: "20A362", darwin: "22.0.0")])
        ])
        var settings = ProfileGenerationSettings()
        settings.modelMinimumIndex = ProfileGenerationSettings.modelOptions.firstIndex(of: "iPhone 7")!
        settings.modelMaximumIndex = ProfileGenerationSettings.modelOptions.firstIndex(of: "iPhone 14 Pro Max")!
        settings.iosMinimumIndex = ProfileGenerationSettings.iosOptions.firstIndex(of: "15.8")!
        settings.iosMaximumIndex = ProfileGenerationSettings.iosOptions.firstIndex(of: "15.8")!

        let generated = try DeviceProfileGenerationService(catalog: catalog).generate(settings: settings, randomIndex: { _ in 0 })
        precondition(generated.productType == "iPhone9,1")
        precondition(generated.board == "D10AP")
        precondition(generated.iosVersion == "15.8" && generated.build == "19H370" && generated.darwin == "21.6.0")
        precondition(generated.memoryBytes == 2 * 1_073_741_824)
        precondition(generated.diskTotalBytes == 32 * 1_073_741_824)
        precondition(generated.propertyList["model"] as? String == "iPhone9,1")
        var japan = ProfileLocalization(ProfileLocalization.presets.first { $0.locale == "ja-JP" }!)
        let payload = generated.activationPayload(japan)
        precondition(payload["country"] as? String == "jp")
        precondition(payload["locale"] as? String == "ja_JP")
        precondition(payload["preferredLanguage"] as? String == "ja-JP")
        precondition(payload["timeZone"] as? String == "Asia/Tokyo")
        japan.automatic = false
        japan.language = "en"
        precondition(generated.activationPayload(japan)["preferredLanguage"] as? String == "en-JP")
        precondition(generated.activationPayload(nil)["locale"] == nil)
        let manual = generated.activationPayload(japan)
        precondition(manual["latitude"] as? Double == 35.6812)
        precondition(manual["longitude"] as? Double == 139.7671)
        precondition(manual["carrier"] as? String == "NTT DOCOMO")
        precondition(manual["mcc"] as? String == "440" && manual["mnc"] as? String == "10")
        precondition(manual["ssid"] as? String == payload["ssid"] as? String)
        precondition(manual["bssid"] as? String == payload["bssid"] as? String)
        var addresses = Set<String>()
        let requested = Set(["ja-JP", "en-SG", "ko-KR", "zh-Hant-TW", "zh-Hant-HK", "ar-AE", "ar-SA"])
        precondition(requested.isSubset(of: Set(ProfileLocalization.presets.map(\.locale))))
        for preset in ProfileLocalization.presets {
            let network = generated.activationPayload(ProfileLocalization(preset))
            precondition(network["preferredLanguage"] as? String == preset.locale)
            precondition(network["locale"] as? String == preset.locale.replacingOccurrences(of: "-", with: "_"))
            precondition(TimeZone(identifier: preset.zone) != nil)
            precondition(network["latitude"] as? Double == preset.location.latitude)
            precondition(network["longitude"] as? Double == preset.location.longitude)
            precondition(network["carrier"] as? String == preset.network.carrier)
            precondition((network["ssid"] as? String)?.hasPrefix(preset.network.ssid + "-") == true)
            let address = network["bssid"] as! String
            precondition(address.hasPrefix("02:") && address.count == 17)
            precondition(addresses.insert(address).inserted)
        }

        settings.iosMinimumIndex = ProfileGenerationSettings.iosOptions.firstIndex(of: "18.0")!
        settings.iosMaximumIndex = settings.iosMinimumIndex
        do {
            _ = try DeviceProfileGenerationService(catalog: catalog).generate(settings: settings, randomIndex: { _ in 0 })
            fatalError("Expected noCompatibleProfile")
        } catch DeviceProfileGenerationServiceError.noCompatibleProfile {
            // Expected: no config should be produced for an impossible range.
        }

        print("Device profile generator tests passed.")
    }
}

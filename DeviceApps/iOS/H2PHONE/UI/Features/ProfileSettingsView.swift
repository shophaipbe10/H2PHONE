import SwiftUI

struct ProfileSettingsView: View {
    @EnvironmentObject private var store: H2Store

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 16) {
                Text("Thông tin sẽ random").font(.title3.bold())
                H2Card {
                    VStack(alignment: .leading, spacing: 8) {
                        Text("Khoảng thiết bị").font(.headline)
                        Picker("Từ iPhone", selection: modelMinimumBinding) { modelOptions }
                        Divider()
                        Picker("Đến iPhone", selection: modelMaximumBinding) { modelOptions }
                    }
                }
                .opacity(store.generationSettings.randomizeModel ? 1 : 0.45)
                .disabled(!store.generationSettings.randomizeModel)
                H2Card {
                    VStack(alignment: .leading, spacing: 8) {
                        Text("Khoảng iOS").font(.headline)
                        Picker("Từ iOS", selection: iosMinimumBinding) { iosOptions }
                        Divider()
                        Picker("Đến iOS", selection: iosMaximumBinding) { iosOptions }
                    }
                }
                .opacity(store.generationSettings.randomizeIOS ? 1 : 0.45)
                .disabled(!store.generationSettings.randomizeIOS)
                Label("Chỉ random trong phạm vi tương thích với model đã chọn.", systemImage: "info.circle")
                    .font(.caption).foregroundStyle(Palette.blue).padding(14)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(Palette.pale, in: RoundedRectangle(cornerRadius: 14))
                ForEach(ProfileCapabilityGroup.allCases) { group in
                    if group == .locale {
                        localizationCard
                    } else {
                        H2Card {
                            DisclosureGroup {
                                VStack(spacing: 0) {
                                    ForEach(ProfileRandomField.allCases.filter { $0.group == group }) { field in
                                        capabilityRow(field)
                                        if field.id != ProfileRandomField.allCases.filter({ $0.group == group }).last?.id { Divider() }
                                    }
                                }.padding(.top, 8)
                            } label: {
                                Text(group.rawValue).font(.headline)
                            }
                        }
                    }
                }
                Text("Tự động lưu thay đổi").font(.caption).foregroundStyle(.secondary).frame(maxWidth: .infinity)
            }.padding(16)
        }
        .background(Palette.background)
        .navigationTitle("Cài đặt tạo Profile")
        .navigationBarTitleDisplayMode(.inline)
    }

    private var modelOptions: some View { ForEach(Array(ProfileGenerationSettings.modelOptions.enumerated()), id: \.offset) { Text($0.element).tag($0.offset) } }
    private var iosOptions: some View { ForEach(Array(ProfileGenerationSettings.iosOptions.enumerated()), id: \.offset) { Text($0.element).tag($0.offset) } }
    @ViewBuilder private func capabilityRow(_ field: ProfileRandomField) -> some View {
        if field.isConfigurable {
            let _ = store.generationSettings.isEnabled(field)
            VStack(alignment: .leading, spacing: 4) {
                HStack(spacing: 10) {
                    Text(field.title).font(.subheadline).layoutPriority(1)
                    Spacer(minLength: 8)
                    Toggle("", isOn: fieldBinding(field))
                        .labelsHidden()
                        .tint(Palette.blue)
                        .fixedSize(horizontal: true, vertical: false)
                        .padding(.trailing, 2)
                }
                Text("Ví dụ: \(regionalExample(field) ?? field.example)")
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .padding(.vertical, 9)
        } else {
            VStack(alignment: .leading, spacing: 4) {
                HStack(alignment: .top, spacing: 8) {
                    Text(field.title)
                        .font(.subheadline)
                        .fixedSize(horizontal: false, vertical: true)
                        .layoutPriority(1)
                    Spacer(minLength: 8)
                    Text(fixedFieldStatus(field))
                        .font(.caption2.bold()).foregroundStyle(.secondary)
                        .fixedSize(horizontal: true, vertical: false)
                        .padding(.horizontal, 8).padding(.vertical, 4).background(Color.secondary.opacity(0.1), in: Capsule())
                }
                Text("Ví dụ: \(field.example)")
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
                Text(fixedFieldNote(field))
                    .font(.caption2)
                    .foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .padding(.vertical, 9)
        }
    }
    private func regionalExample(_ field: ProfileRandomField) -> String? {
        guard let preset = (store.generationSettings.localization ?? ProfileLocalization()).countryPreset else { return nil }
        let network = preset.network
        switch field {
        case .carrier: return "\(network.carrier) - \(network.mcc)/\(network.mnc) - \(preset.country)"
        case .wifi: return "\(network.ssid)-A1B2C3"
        case .location: return "\(preset.location.city) · \(preset.location.latitude), \(preset.location.longitude)"
        default: return nil
        }
    }

    private var localizationCard: some View {
        let value = store.generationSettings.localization ?? ProfileLocalization()
        let presets = ProfileLocalization.presets
        let names = Locale(identifier: "vi_VN")
        let binding = Binding<ProfileLocalization>(
            get: { store.generationSettings.localization ?? ProfileLocalization() },
            set: { selection in
                var settings = store.generationSettings
                settings.localization = selection
                store.updateGenerationSettings(settings)
            }
        )
        return H2Card {
            DisclosureGroup {
                VStack(alignment: .leading, spacing: 10) {
                    Picker("Chế độ", selection: Binding(get: { value.automatic }, set: { automatic in
                        if automatic, let preset = presets.first(where: { $0.country == value.country }) {
                            binding.wrappedValue = ProfileLocalization(preset)
                        } else {
                            binding.automatic.wrappedValue = automatic
                        }
                    })) {
                        Text("Theo quốc gia").tag(true)
                        Text("Thủ công").tag(false)
                    }.pickerStyle(.segmented)
                    Picker("Quốc gia/Vùng", selection: Binding(get: { value.country }, set: { country in
                        if value.automatic, let preset = presets.first(where: { $0.country == country }) {
                            binding.wrappedValue = ProfileLocalization(preset)
                        } else {
                            binding.country.wrappedValue = country
                        }
                    })) {
                        ForEach(presets, id: \.country) { Text($0.country).tag($0.country) }
                    }
                    Group {
                        Picker("Ngôn ngữ", selection: binding.language) {
                            ForEach(Set(presets.map(\.language)).sorted(), id: \.self) { code in
                                Text(names.localizedString(forIdentifier: code) ?? code).tag(code)
                            }
                        }
                        Picker("Locale", selection: binding.locale) {
                            ForEach(presets, id: \.locale) { Text($0.locale).tag($0.locale) }
                        }
                        Picker("Ngày giờ", selection: binding.format) {
                            ForEach(Set(presets.map(\.format)).sorted(), id: \.self) { Text($0).tag($0) }
                        }
                        Picker("Tiền tệ", selection: binding.currency) {
                            ForEach(Set(presets.map(\.currency)).sorted(), id: \.self) { Text($0).tag($0) }
                        }
                    }.disabled(value.automatic)
                    Picker("Múi giờ", selection: binding.zone) {
                        ForEach(TimeZone.knownTimeZoneIdentifiers, id: \.self) { Text($0).tag($0) }
                    }
                    Text(value.dateText(Date()) + " · " + (12345.67).formatted(.currency(code: value.currency).locale(Locale(identifier: value.locale))))
                        .font(.subheadline)
                    if let active = store.active, !active.isOriginal, active.generatedProfile != nil {
                        Divider()
                        Text("\(active.name) · Vùng hiện tại: \(active.displayRegion)")
                            .font(.caption).foregroundStyle(.secondary)
                        Button("Áp dụng cho profile hiện tại") {
                            store.applyActiveLocalization()
                        }
                        .buttonStyle(.borderedProminent)
                        .disabled(active.localization == value || value.countryPreset == nil ||
                                  store.operation != .idle || !store.updatingFakeInfoIDs.isEmpty)
                        Text("Giữ nguyên dữ liệu ứng dụng. Vùng đã chọn cũng sẽ dùng cho profile mới.")
                            .font(.caption).foregroundStyle(.secondary)
                    } else {
                        Text("Lựa chọn này sẽ dùng cho profile mới. Profile gốc giữ nguyên cài đặt iOS.")
                            .font(.caption).foregroundStyle(.secondary)
                    }
                }.pickerStyle(.menu).padding(.top, 8)
            } label: {
                Text("Quốc gia & ngôn ngữ").font(.headline)
            }
        }
    }

    private func fixedFieldStatus(_ field: ProfileRandomField) -> String {
        switch field {
        case .webScreen: return "Theo Profile"
        case .browserNavigator, .canvas, .audio, .fonts, .mediaCodecs: return "Theo WebKit"
        case .permissions, .mediaDevices: return "Quy tắc chung"
        default: return "Không random"
        }
    }
    private func fixedFieldNote(_ field: ProfileRandomField) -> String {
        switch field {
        case .webScreen:
            return "Kích thước màn hình và DPR lấy từ profile."
        case .browserNavigator:
            return "Platform, vendor và ngôn ngữ do WebKit cung cấp; User-Agent có mục cài đặt riêng."
        case .canvas, .audio, .fonts, .mediaCodecs:
            return "Dùng dữ liệu/khả năng WebKit thật, không thêm nhiễu giả."
        case .permissions, .mediaDevices:
            return "Safari dùng WebKit; ứng dụng khác áp dụng quy tắc chung, không theo profile."
        default:
            return "Không được sinh ngẫu nhiên theo profile."
        }
    }
    private func fieldBinding(_ field: ProfileRandomField) -> Binding<Bool> { Binding(get: { store.generationSettings.isEnabled(field) }, set: { value in var copy = store.generationSettings; copy.setEnabled(value, for: field); store.updateGenerationSettings(copy) }) }
    private var modelMinimumBinding: Binding<Int> { Binding(get: { store.generationSettings.modelMinimumIndex }, set: { var copy = store.generationSettings; copy.setModelMinimum($0); store.updateGenerationSettings(copy) }) }
    private var modelMaximumBinding: Binding<Int> { Binding(get: { store.generationSettings.modelMaximumIndex }, set: { var copy = store.generationSettings; copy.setModelMaximum($0); store.updateGenerationSettings(copy) }) }
    private var iosMinimumBinding: Binding<Int> { Binding(get: { store.generationSettings.iosMinimumIndex }, set: { var copy = store.generationSettings; copy.setIOSMinimum($0); store.updateGenerationSettings(copy) }) }
    private var iosMaximumBinding: Binding<Int> { Binding(get: { store.generationSettings.iosMaximumIndex }, set: { var copy = store.generationSettings; copy.setIOSMaximum($0); store.updateGenerationSettings(copy) }) }
}


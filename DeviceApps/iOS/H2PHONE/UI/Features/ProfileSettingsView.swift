import SwiftUI

struct ProfileSettingsView: View {
    @EnvironmentObject private var store: H2Store

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 16) {
                Text("Thông tin sẽ random").font(.title3.bold())
                ForEach(ProfileCapabilityGroup.allCases) { group in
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
                Text("Ví dụ: \(field.example)")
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


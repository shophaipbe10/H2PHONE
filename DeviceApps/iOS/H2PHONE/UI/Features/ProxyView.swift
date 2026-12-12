import SwiftUI

struct ProxyView: View {
    @State private var settings = ProxySettings()
    @State private var endpoint = ""
    @State private var status: String?
    @State private var loaded = false
    @State private var applyingTunnel = false
    @State private var disconnectingTunnel = false
    @State private var tunnelConnected = false
    @FocusState private var isInputFocused: Bool

    var body: some View {
        NavigationStack {
            Form {
                Section {
                    Picker("Loại", selection: $settings.kind) {
                        ForEach(ProxyKind.allCases) { Text($0.title).tag($0) }
                    }
                    TextField("IP:Port", text: $endpoint)
                        .textInputAutocapitalization(.never)
                        .autocorrectionDisabled()
                        .keyboardType(.URL)
                        .focused($isInputFocused)
                    TextField("Tên đăng nhập (nếu có)", text: $settings.username).textInputAutocapitalization(.never).autocorrectionDisabled()
                        .focused($isInputFocused)
                    TextField("Mật khẩu (nếu có)", text: $settings.password)
                        .focused($isInputFocused)
                } header: {
                    Text("Máy chủ")
                }
                .disabled(tunnelConnected || applyingTunnel)

                Section {
                    HStack(spacing: 0) {
                        Button(role: tunnelConnected ? .destructive : nil) {
                            isInputFocused = false
                            if tunnelConnected { stopTunnel() } else { startTunnel() }
                        } label: {
                            HStack(spacing: 9) {
                                if applyingTunnel {
                                    ProgressView()
                                        .controlSize(.small)
                                        .accessibilityLabel(disconnectingTunnel ? "Đang ngắt kết nối proxy" : "Đang kết nối proxy")
                                } else {
                                    Text(buttonTitle)
                                }
                            }
                            .frame(maxWidth: .infinity)
                            .padding(.vertical, 11)
                            .contentShape(Rectangle())
                        }
                        .buttonStyle(.borderless)
                        .disabled(applyingTunnel || (!tunnelConnected && !isEndpointValid))

                        Divider()

                        Button(role: .destructive) {
                            clearProxyFields()
                        } label: {
                            HStack(spacing: 6) {
                                Image(systemName: "trash")
                                Text("Clear")
                            }
                                .foregroundStyle(isClearEnabled ? Color.red : Color.secondary)
                                .frame(maxWidth: .infinity)
                                .padding(.vertical, 11)
                                .contentShape(Rectangle())
                        }
                        .buttonStyle(.borderless)
                        .disabled(!isClearEnabled)
                    }
                    .frame(maxWidth: .infinity)
                    .listRowInsets(EdgeInsets())
                } footer: {
                    VStack(alignment: .leading, spacing: 6) {
                        if let status {
                            Text(status).foregroundStyle(.red)
                        }
                    }
                }

            }
            .navigationTitle("Cấu hình Proxy")
            .navigationBarTitleDisplayMode(.inline)
            .task {
                load()
                refreshTunnelStatus()
                while !Task.isCancelled {
                    try? await Task.sleep(nanoseconds: 2_000_000_000)
                    refreshTunnelStatus()
                }
            }
            .onChange(of: applyingTunnel) { _ in isInputFocused = false }
        }
    }

    private var isEndpointValid: Bool {
        parsedEndpoint != nil
    }

    private var hasStoredContent: Bool {
        !endpoint.isEmpty || !settings.username.isEmpty || !settings.password.isEmpty
    }

    private var isClearEnabled: Bool {
        hasStoredContent && !applyingTunnel && !tunnelConnected
    }

    private var buttonTitle: String {
        return tunnelConnected ? "Ngắt kết nối proxy" : "Kết nối proxy"
    }

    private var parsedEndpoint: (host: String, port: String)? {
        let value = endpoint.trimmingCharacters(in: .whitespacesAndNewlines)
        let host: String
        let port: String
        if value.hasPrefix("["), let closing = value.firstIndex(of: "]") {
            let separator = value.index(after: closing)
            guard separator < value.endIndex, value[separator] == ":" else { return nil }
            host = String(value[value.index(after: value.startIndex)..<closing])
            port = String(value[value.index(after: separator)...])
        } else {
            guard let separator = value.lastIndex(of: ":") else { return nil }
            host = String(value[..<separator]).trimmingCharacters(in: .whitespacesAndNewlines)
            port = String(value[value.index(after: separator)...]).trimmingCharacters(in: .whitespacesAndNewlines)
        }
        guard !host.isEmpty, (1...65535).contains(Int(port) ?? 0) else { return nil }
        return (host, port)
    }

    private func load() {
        guard !loaded else { return }
#if THEOS
        settings = ProxySettings(propertyList: H2ProxyConfigService.configuration())
#endif
        if !settings.host.isEmpty, !settings.port.isEmpty {
            let displayedHost = settings.host.contains(":") ? "[\(settings.host)]" : settings.host
            endpoint = "\(displayedHost):\(settings.port)"
        }
        loaded = true
    }

    private func startTunnel() {
        guard !applyingTunnel else { return }
        guard let parsedEndpoint else { status = "IP:Port không hợp lệ."; return }
        settings.host = parsedEndpoint.host
        settings.port = parsedEndpoint.port
        guard settings.username.isEmpty == settings.password.isEmpty else {
            status = "Cần nhập đủ cả tên đăng nhập và mật khẩu, hoặc để trống cả hai."
            return
        }
        settings.enabled = true
#if THEOS
        var failure: NSString?
        guard H2ProxyConfigService.saveConfiguration(settings.propertyList, failureMessage: &failure) else {
            status = (failure as String?) ?? "Không thể lưu cấu hình proxy."
            return
        }
        applyingTunnel = true
        disconnectingTunnel = false
        let type = settings.kind.rawValue, host = settings.host, port = settings.port
        let username = settings.username, password = settings.password
        H2TunnelManager.startType(type, host: host, port: port, username: username, password: password) { success, message in
            DispatchQueue.main.async {
                applyingTunnel = false
                disconnectingTunnel = false
                tunnelConnected = success
                let fullMessage = message ?? "Không thể khởi động TUN proxy."
                status = success ? nil : (fullMessage.components(separatedBy: "\n").first ?? fullMessage)
            }
        }
#else
        status = "Chỉ có thể áp dụng trên bản cài cho thiết bị jailbreak."
#endif
    }

    private func stopTunnel() {
        guard !applyingTunnel else { return }
#if THEOS
        applyingTunnel = true
        disconnectingTunnel = true
        H2TunnelManager.stop { success, message in
            DispatchQueue.main.async {
                applyingTunnel = false
                disconnectingTunnel = false
                if success {
                    tunnelConnected = false
                    settings.enabled = false
                    var saveFailure: NSString?
                    if !H2ProxyConfigService.saveConfiguration(settings.propertyList, failureMessage: &saveFailure), let saveFailure {
                        status = saveFailure as String
                        return
                    }
                }
                status = success ? nil : (message ?? "Không thể dừng TUN proxy.")
            }
        }
#else
        status = "Chỉ có thể khôi phục trên thiết bị jailbreak."
#endif
    }

    private func clearProxyFields() {
        guard !applyingTunnel, !tunnelConnected else { return }
        isInputFocused = false
        endpoint = ""
        settings.host = ""
        settings.port = ""
        settings.username = ""
        settings.password = ""
        settings.enabled = false
        status = nil
#if THEOS
        var failure: NSString?
        if !H2ProxyConfigService.saveConfiguration(settings.propertyList, failureMessage: &failure) {
            status = (failure as String?) ?? "Không thể xóa cấu hình proxy đã lưu."
        }
#endif
    }

    private func refreshTunnelStatus() {
#if THEOS
        H2TunnelManager.status { connected, transitioning, message in
            DispatchQueue.main.async {
                tunnelConnected = connected
                applyingTunnel = transitioning
                if let message { status = message }
            }
        }
#endif
    }
}

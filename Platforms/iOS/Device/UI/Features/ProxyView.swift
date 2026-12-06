import SwiftUI
import UIKit

struct ProxyView: View {
    @State private var settings = ProxySettings()
    @State private var endpoint = ""
    @State private var status: String?
    @State private var loaded = false
    @State private var applyingTunnel = false
    @State private var tunnelConnected = false
    @State private var tunnelLog = ""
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
                } footer: {
                    Label("Proxy IPv4 TCP/DNS; IPv6 và UDP/QUIC bị chặn. Không fallback về IP gốc khi đang kết nối.", systemImage: "info.circle")
                        .font(.subheadline.weight(.medium))
                        .foregroundStyle(Color(red: 0.10, green: 0.48, blue: 0.25))
                }
                .disabled(tunnelConnected || applyingTunnel)

                Section {
                    Button(role: tunnelConnected ? .destructive : nil) {
                        isInputFocused = false
                        if tunnelConnected { stopTunnel() } else { startTunnel() }
                    } label: {
                        Text(tunnelConnected ? "Ngắt kết nối proxy" : "Kết nối proxy")
                            .frame(maxWidth: .infinity)
                            .padding(.vertical, 11)
                            .contentShape(Rectangle())
                    }
                    .buttonStyle(.borderless)
                    .disabled(applyingTunnel || (!tunnelConnected && !isEndpointValid))
                    .listRowInsets(EdgeInsets())
                } footer: {
                    VStack(alignment: .leading, spacing: 6) {
                        if let status {
                            Text(status).foregroundStyle(.red)
                        }
                        if !tunnelLog.isEmpty {
                            Text(tunnelLog)
                                .font(.caption.monospaced())
                                .foregroundStyle(.secondary)
                                .textSelection(.enabled)
                            Button {
                                UIPasteboard.general.string = tunnelLog
                            } label: {
                                Label("Sao chép log", systemImage: "doc.on.doc")
                            }
                            .font(.subheadline.weight(.medium))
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
        tunnelLog = ""
        H2TunnelManager.clearDiagnosticLog()
        H2TunnelManager.appendDiagnosticLog("[PASS] Đã kiểm tra và lưu cấu hình proxy (mật khẩu được ẩn khỏi log)")
        let type = settings.kind.rawValue, host = settings.host, port = settings.port
        let username = settings.username, password = settings.password
        // Remove the legacy Wi-Fi proxy first. Leaving both paths active can create
        // a proxy loop when the TUN engine opens its authenticated upstream socket.
        DispatchQueue.global(qos: .userInitiated).async {
            var ignoredRestoreFailure: NSString?
            H2SystemWiFiProxyClient.setPreferXPC(true)
            let restored = H2SystemWiFiProxyClient.restoreWithErrorMessage(&ignoredRestoreFailure)
            H2TunnelManager.appendDiagnosticLog(restored
                ? "[PASS] Đã dọn cấu hình proxy Wi-Fi cũ"
                : "[INFO] Không dọn được proxy Wi-Fi cũ: \((ignoredRestoreFailure as String?) ?? "không có chi tiết")")
            DispatchQueue.main.async {
                UserDefaults.standard.set(false, forKey: "h2.systemWiFiProxyApplied")
                H2TunnelManager.startType(type, host: host, port: port, username: username, password: password) { success, message in
                    DispatchQueue.main.async {
                        applyingTunnel = false
                        tunnelConnected = success
                        let fullMessage = message ?? "Không thể khởi động TUN proxy."
                        status = success ? nil : (fullMessage.components(separatedBy: "\n").first ?? fullMessage)
                        tunnelLog = H2TunnelManager.diagnosticLog()
                    }
                }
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
        H2TunnelManager.stop { success, message in
            DispatchQueue.main.async {
                applyingTunnel = false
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
                if !success { tunnelLog = H2TunnelManager.diagnosticLog() }
            }
        }
#else
        status = "Chỉ có thể khôi phục trên thiết bị jailbreak."
#endif
    }

    private func refreshTunnelStatus() {
#if THEOS
        H2TunnelManager.status { connected, transitioning, message in
            DispatchQueue.main.async {
                tunnelConnected = connected
                applyingTunnel = transitioning
                if let message { status = message }
                if !connected && !transitioning { tunnelLog = H2TunnelManager.diagnosticLog() }
            }
        }
#endif
    }
}

import Foundation
import Network

enum ProbeError: LocalizedError {
    case message(String)
    var errorDescription: String? { if case .message(let s) = self { return s }; return nil }
}

/// Loopback only: forwarded over an already trusted USB mux connection.
/// One bounded request per connection. No screen capture or HID service.
final class ProbeHTTP {
    private let queue = DispatchQueue(label: "h2.eventprobe.http")
    private var listener: NWListener?
    private let handler: @MainActor ([String: Any]) async throws -> [String: Any]
    init(handler: @escaping @MainActor ([String: Any]) async throws -> [String: Any]) { self.handler = handler }
    func start(port: UInt16) throws {
        let params = NWParameters.tcp
        params.requiredLocalEndpoint = .hostPort(host: .ipv4(.loopback), port: NWEndpoint.Port(rawValue: port)!)
        let listener = try NWListener(using: params); self.listener = listener
        listener.newConnectionHandler = { [weak self] connection in
            guard let self else { connection.cancel(); return }
            connection.start(queue: self.queue)
            self.queue.asyncAfter(deadline: .now() + 8) { connection.cancel() }
            self.receive(connection, data: Data())
        }
        listener.start(queue: queue)
    }
    private func receive(_ connection: NWConnection, data: Data) {
        connection.receive(minimumIncompleteLength: 1, maximumLength: 16384) { [weak self] bytes, _, done, error in
            guard let self else { connection.cancel(); return }
            var data = data; if let bytes { data.append(bytes) }
            guard error == nil, data.count <= 65536 else { connection.cancel(); return }
            guard let end = data.range(of: Data("\r\n\r\n".utf8)) else {
                if done { connection.cancel() } else { self.receive(connection, data: data) }; return
            }
            guard end.upperBound <= 8192,
                  let header = String(data: data[..<end.lowerBound], encoding: .utf8),
                  header.hasPrefix("POST /probe HTTP/1.1\r\n") else { connection.cancel(); return }
            let fields = header.components(separatedBy: "\r\n").dropFirst().map { $0.split(separator: ":", maxSplits: 1) }
            guard !fields.contains(where: { $0.first?.lowercased() == "transfer-encoding" }) else { connection.cancel(); return }
            let lengths = fields.filter { $0.count == 2 && $0[0].lowercased() == "content-length" }
            guard lengths.count == 1, let length = Int(lengths[0][1].trimmingCharacters(in: .whitespaces)),
                  length > 0, length <= 32768 else { connection.cancel(); return }
            let needed = end.upperBound + length
            guard data.count >= needed else { if done { connection.cancel() } else { self.receive(connection, data: data) }; return }
            guard data.count == needed else { connection.cancel(); return }
            let body = data[end.upperBound..<needed]
            Task { @MainActor in
                let response: [String: Any]
                do {
                    guard let request = try JSONSerialization.jsonObject(with: body) as? [String: Any] else { throw ProbeError.message("Invalid JSON object") }
                    response = ["result": try await self.handler(request)]
                } catch { response = ["error": error.localizedDescription] }
                let payload = (try? JSONSerialization.data(withJSONObject: response)) ?? Data("{}".utf8)
                var packet = Data("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: \(payload.count)\r\nConnection: close\r\n\r\n".utf8)
                packet.append(payload)
                connection.send(content: packet, completion: .contentProcessed { _ in connection.cancel() })
            }
        }
    }
}

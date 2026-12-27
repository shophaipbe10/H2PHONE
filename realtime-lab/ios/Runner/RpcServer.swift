import Foundation
import Network

final class RpcServer {
    private let queue = DispatchQueue(label: "h2.runner.http")
    private var listener: NWListener?
    private let session: TouchSession
    @MainActor init() { session = TouchSession() }
    func start() throws {
        let params = NWParameters.tcp
        params.requiredLocalEndpoint = .hostPort(host: .ipv4(.loopback), port: 12004)
        params.allowLocalEndpointReuse = true
        let listener = try NWListener(using: params); self.listener = listener
        listener.newConnectionHandler = { [weak self] connection in
            guard let self = self else { return }; connection.start(queue: self.queue); self.receive(connection, buffer: Data())
        }
        listener.start(queue: queue)
    }
    private func receive(_ connection: NWConnection, buffer: Data) {
        connection.receive(minimumIncompleteLength: 1, maximumLength: 32768) { [weak self] bytes, _, complete, error in
            guard let self = self else { connection.cancel(); return }
            var buffer = buffer; if let bytes = bytes { buffer.append(bytes) }
            if error != nil || complete || buffer.count > 65536 { connection.cancel(); return }
            guard let end = buffer.range(of: Data("\r\n\r\n".utf8)) else { self.receive(connection, buffer: buffer); return }
            guard end.upperBound <= 8192, let header = String(data: buffer[..<end.lowerBound], encoding: .utf8), header.hasPrefix("POST /rpc HTTP/1.1\r\n") else { connection.cancel(); return }
            let lengths = header.components(separatedBy: "\r\n").compactMap { line -> Int? in
                let parts = line.split(separator: ":", maxSplits: 1)
                guard parts.count == 2, parts[0].lowercased() == "content-length" else { return nil }
                return Int(parts[1].trimmingCharacters(in: .whitespaces))
            }
            guard lengths.count == 1, let length = lengths.first, length > 0 && length <= 32768 else { connection.cancel(); return }
            let needed = end.upperBound + length
            guard buffer.count >= needed else { self.receive(connection, buffer: buffer); return }
            let body = Data(buffer[end.upperBound..<needed]), remainder = Data(buffer[needed...])
            Task { @MainActor in
                var id: Any = NSNull()
                let response: [String: Any]
                do {
                    guard let request = try JSONSerialization.jsonObject(with: body) as? [String: Any],
                        request["jsonrpc"] as? String == "2.0", let method = request["method"] as? String,
                        let params = request["params"] as? [String: Any] else { throw LabError.message("JSON-RPC không hợp lệ") }
                    id = request["id"] ?? NSNull()
                    let result = try await self.session.handle(method: method, params: params)
                    response = ["jsonrpc": "2.0", "id": id, "result": result]
                } catch { response = ["jsonrpc": "2.0", "id": id, "error": ["code": -32000, "message": error.localizedDescription]] }
                let payload = (try? JSONSerialization.data(withJSONObject: response)) ?? Data("{}".utf8)
                var packet = Data("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: \(payload.count)\r\nConnection: keep-alive\r\n\r\n".utf8); packet.append(payload)
                connection.send(content: packet, completion: .contentProcessed { error in
                    if error != nil { connection.cancel(); return }
                    // Host never pipelines requests. Reject unexpected pending data
                    // rather than silently misordering two touch requests.
                    if !remainder.isEmpty { connection.cancel(); return }
                    self.receive(connection, buffer: Data())
                })
            }
        }
    }
}

import Foundation
import Network

// Single USB-forwarded viewer. The listener binds device loopback, not LAN.
final class VideoServer {
    private let queue = DispatchQueue(label: "h2.video.socket")
    private var listener: NWListener?
    private var client: NWConnection?
    private var generation = 0
    private var reserved = false
    private var needsKey = true
    var onKeyframe: (() -> Void)?
    func start() throws {
        let params = NWParameters.tcp
        params.requiredLocalEndpoint = .hostPort(host: .ipv4(.loopback), port: 12005)
        params.allowLocalEndpointReuse = true
        let listener = try NWListener(using: params)
        self.listener = listener
        listener.newConnectionHandler = { [weak self] connection in
            guard let self = self else { return }
            self.client?.cancel(); self.client = connection
            self.generation += 1; self.reserved = false; self.needsKey = true
            connection.stateUpdateHandler = { [weak self, weak connection] state in
                guard let self = self, let connection = connection, self.client === connection else { return }
                switch state {
                case .ready: self.onKeyframe?(); self.receive(connection)
                case .failed, .cancelled: self.client = nil; self.reserved = false
                default: break
                }
            }
            connection.start(queue: self.queue)
        }
        listener.start(queue: queue)
    }
    private func receive(_ connection: NWConnection) {
        connection.receive(minimumIncompleteLength: 1, maximumLength: 32) { [weak self, weak connection] bytes, _, complete, error in
            guard let self = self, let connection = connection, self.client === connection else { return }
            if bytes?.contains(1) == true { self.needsKey = true; self.onKeyframe?() }
            if complete || error != nil { connection.cancel(); return }
            self.receive(connection)
        }
    }
    func reserve() -> Bool {
        queue.sync { guard client != nil && !reserved else { return false }; reserved = true; return true }
    }
    func releaseReservation() { queue.async { self.reserved = false } }
    func send(_ body: Data, key: Bool) {
        queue.async {
            guard let client = self.client else { self.reserved = false; return }
            if self.needsKey && !key { self.reserved = false; self.onKeyframe?(); return }
            if key { self.needsKey = false }
            var packet = Data(); packet.appendBE(UInt32(body.count)); packet.append(body)
            let generation = self.generation
            client.send(content: packet, completion: .contentProcessed { error in
                guard self.generation == generation else { return }
                self.reserved = false
                if error != nil { client.cancel() }
            })
        }
    }
    func stop() { queue.sync { client?.cancel(); client = nil; listener?.cancel(); listener = nil; reserved = false } }
}
extension Data {
    mutating func appendBE<T: FixedWidthInteger>(_ value: T) {
        var big = value.bigEndian
        Swift.withUnsafeBytes(of: &big) { append(contentsOf: $0) }
    }
}

import UIKit

@main
final class ProbeApp: UIResponder, UIApplicationDelegate {
    var window: UIWindow?
    private var server: ProbeHTTP?
    func application(_ application: UIApplication, didFinishLaunchingWithOptions options: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        let receiver = ReceiverView(frame: UIScreen.main.bounds)
        let controller = UIViewController(); controller.view = receiver
        let window = UIWindow(frame: UIScreen.main.bounds); window.rootViewController = controller
        self.window = window; window.makeKeyAndVisible()
        let server = ProbeHTTP { [weak receiver] request in
            guard let receiver else { throw ProbeError.message("Receiver unavailable") }
            switch request["method"] as? String {
            case "observe": return receiver.snapshot()
            case "reset":
                guard receiver.activeCount == 0 else { throw ProbeError.message("Cannot reset while a real contact is active") }
                receiver.reset(); return receiver.snapshot()
            default: throw ProbeError.message("Receiver supports observe/reset only")
            }
        }
        do { try server.start(port: 12017); self.server = server }
        catch { receiver.serverError = error.localizedDescription; receiver.setNeedsDisplay() }
        return true
    }
}

final class ReceiverView: UIView {
    private var ids: [ObjectIdentifier: Int] = [:]
    private var nextID = 1
    private var downs = 0, moves = 0, ups = 0, cancels = 0
    private var rows: [[String: Any]] = []
    private var path = UIBezierPath()
    var serverError: String?
    var activeCount: Int { ids.count }
    override init(frame: CGRect) { super.init(frame: frame); backgroundColor = .systemGroupedBackground; isMultipleTouchEnabled = true }
    required init?(coder: NSCoder) { fatalError("init(coder:) unavailable") }
    func snapshot() -> [String: Any] {
        ["active": ids.count, "down": downs, "move": moves, "up": ups, "cancel": cancels,
         "events": rows, "size": ["width": bounds.width, "height": bounds.height],
         "source": "UIKit receiver callbacks", "liveTouchProven": false]
    }
    func reset() { ids.removeAll(); nextID = 1; downs = 0; moves = 0; ups = 0; cancels = 0; rows.removeAll(); path = UIBezierPath(); setNeedsDisplay() }
    private func record(_ kind: String, touch: UITouch) {
        let key = ObjectIdentifier(touch), p = touch.location(in: self)
        if kind == "down" { ids[key] = nextID; nextID += 1; downs += 1; path.move(to: p) }
        if kind == "move" { moves += 1; path.addLine(to: p) }
        if kind == "up" { ups += 1; path.addLine(to: p) }
        if kind == "cancel" { cancels += 1 }
        if rows.count >= 2048 { rows.removeFirst() }
        rows.append(["phase": kind, "contact": ids[key] ?? -1, "x": p.x, "y": p.y, "touchTimestamp": touch.timestamp, "receivedUptime": ProcessInfo.processInfo.systemUptime])
        if kind == "up" || kind == "cancel" { ids.removeValue(forKey: key) }
        setNeedsDisplay()
    }
    override func touchesBegan(_ touches: Set<UITouch>, with event: UIEvent?) { for t in touches { record("down", touch: t) } }
    override func touchesMoved(_ touches: Set<UITouch>, with event: UIEvent?) { for t in touches { record("move", touch: t) } }
    override func touchesEnded(_ touches: Set<UITouch>, with event: UIEvent?) { for t in touches { record("up", touch: t) } }
    override func touchesCancelled(_ touches: Set<UITouch>, with event: UIEvent?) { for t in touches { record("cancel", touch: t) } }
    override func draw(_ rect: CGRect) {
        UIColor.systemBlue.setStroke(); path.lineWidth = 3; path.stroke()
        let text = "XCTest Event Probe\nContact \(ids.count) · DOWN \(downs)\nMOVE \(moves) · UP \(ups) · CANCEL \(cancels)\n\(serverError ?? "Bằng chứng lấy từ touch thật trong app, không từ RPC.")"
        (text as NSString).draw(in: CGRect(x: 18, y: safeAreaInsets.top + 18, width: bounds.width - 36, height: 140), withAttributes: [.font: UIFont.monospacedSystemFont(ofSize: 14, weight: .medium), .foregroundColor: UIColor.label])
    }
}

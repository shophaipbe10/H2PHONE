import SwiftUI
import UIKit

struct TouchProbeView: View {
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text("Kiểm chứng contact thật").font(.title2.bold())
            Text("Bật Screen Broadcast, chọn máy trên PC rồi kéo trong vùng dưới. Khi còn giữ chuột: Contact phải là 1, MOVE tăng và đường vẽ đi theo. Khi nhả: UP tăng một lần. Chỉ RPC thành công chưa đủ chứng minh điều này.")
                .font(.footnote).foregroundColor(.secondary)
            ProbeSurface().frame(maxWidth: .infinity, maxHeight: .infinity).background(Color(red: 0.93, green: 0.96, blue: 1)).cornerRadius(18)
        }.padding(18).navigationTitle("Live touch test")
    }
}
struct ProbeSurface: UIViewRepresentable {
    func makeUIView(context: Context) -> TouchProbeSurface { TouchProbeSurface() }
    func updateUIView(_ view: TouchProbeSurface, context: Context) {}
}
final class TouchProbeSurface: UIView {
    private var active: Set<ObjectIdentifier> = []
    private var downs = 0, moves = 0, ups = 0, cancels = 0
    private var path = UIBezierPath()
    override init(frame: CGRect) { super.init(frame: frame); isMultipleTouchEnabled = true; backgroundColor = .clear }
    required init?(coder: NSCoder) { fatalError("init(coder:) unavailable") }
    override func touchesBegan(_ touches: Set<UITouch>, with event: UIEvent?) {
        for touch in touches { active.insert(ObjectIdentifier(touch)); downs += 1; path.move(to: touch.location(in: self)) }
        setNeedsDisplay()
    }
    override func touchesMoved(_ touches: Set<UITouch>, with event: UIEvent?) {
        for touch in touches {
            moves += 1
            if moves % 5000 == 0 { path = UIBezierPath(); path.move(to: touch.location(in: self)) }
            path.addLine(to: touch.location(in: self))
        }
        setNeedsDisplay()
    }
    override func touchesEnded(_ touches: Set<UITouch>, with event: UIEvent?) {
        for touch in touches { active.remove(ObjectIdentifier(touch)); ups += 1; path.addLine(to: touch.location(in: self)) }
        setNeedsDisplay()
    }
    override func touchesCancelled(_ touches: Set<UITouch>, with event: UIEvent?) {
        for touch in touches { active.remove(ObjectIdentifier(touch)); cancels += 1 }
        setNeedsDisplay()
    }
    override func draw(_ rect: CGRect) {
        UIColor.systemBlue.setStroke(); path.lineWidth = 3; path.stroke()
        let text = "Contact: \(active.count)   DOWN: \(downs)\nMOVE: \(moves)   UP: \(ups)   CANCEL: \(cancels)"
        let label = CGRect(x: 10, y: 10, width: max(0, bounds.width-20), height: 56)
        UIColor.white.withAlphaComponent(0.94).setFill(); UIBezierPath(roundedRect: label.insetBy(dx: -3, dy: -3), cornerRadius: 8).fill()
        (text as NSString).draw(in: label, withAttributes: [.font: UIFont.monospacedSystemFont(ofSize: 12, weight: .semibold), .foregroundColor: UIColor.darkGray])
    }
}

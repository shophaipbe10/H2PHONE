import SwiftUI
import ReplayKit
import UIKit

@main
struct H2LabApp: App {
    var body: some Scene { WindowGroup { ContentView() } }
}
struct ContentView: View {
    private var version: String { UIDevice.current.systemVersion }
    var body: some View {
        NavigationView {
            ScrollView {
                VStack(alignment: .leading, spacing: 20) {
                    VStack(alignment: .leading, spacing: 8) {
                        Label("USB REALTIME LAB", systemImage: "iphone.and.arrow.forward").font(.caption.bold()).foregroundColor(.blue)
                        Text("Màn hình trên máy tính").font(.largeTitle.bold())
                        Text("Cắm USB, Trust máy tính và mở H2RealtimeLab.exe. Máy tính sẽ tự tìm iPhone này.").foregroundColor(.secondary)
                    }
                    VStack(spacing: 14) {
                        Image(systemName: "rectangle.on.rectangle").font(.system(size: 44)).foregroundColor(.blue)
                        Text("Bắt đầu chiếu màn hình").font(.headline)
                        BroadcastPicker().frame(width: 64, height: 64)
                        Text("Nhấn biểu tượng, chọn H2 Lab Screen rồi xác nhận Bắt đầu truyền phát. Dừng từ chỉ báo ghi màn hình của iOS.").font(.footnote).foregroundColor(.secondary).multilineTextAlignment(.center)
                    }.frame(maxWidth: .infinity).padding(22).background(Color.white).cornerRadius(20)
                    VStack(alignment: .leading, spacing: 12) {
                        Label("H.264 · 30 FPS · cạnh dài 1280 px", systemImage: "film")
                        Label("Mã hóa trên iPhone bằng VideoToolbox", systemImage: "cpu")
                        Label("Kết nối USB · TCP 12005", systemImage: "cable.connector")
                        Divider()
                        Text("Điều khiển thử nghiệm").font(.headline)
                        Text("Cài thêm H2LabRunner đã ký và bật Developer Mode. EXE sẽ thử khởi động XCTest. Kéo chuột liên tục đang là tính năng thử nghiệm; hãy kiểm tra trực tiếp màn hình iPhone.").font(.footnote).foregroundColor(.secondary)
                    }.padding(18).background(Color.white).cornerRadius(20)
                    NavigationLink(destination: TouchProbeView()) {
                        Label("Mở bảng test kéo realtime", systemImage: "hand.draw.fill")
                            .font(.headline).frame(maxWidth: .infinity).padding(16)
                    }.buttonStyle(.borderedProminent)
                    HStack { Text(UIDevice.current.name); Spacer(); Text("iOS \(version)") }.font(.footnote).foregroundColor(.secondary)
                    Text("H2 Lab 0.1 · video và thử đồng bộ nhiều máy").font(.caption).foregroundColor(.secondary)
                }.padding(20)
            }.background(Color(red: 0.95, green: 0.97, blue: 1)).navigationTitle("H2 Lab").navigationBarTitleDisplayMode(.inline)
        }.navigationViewStyle(.stack).preferredColorScheme(.light)
    }
}
struct BroadcastPicker: UIViewRepresentable {
    func makeUIView(context: Context) -> RPSystemBroadcastPickerView {
        let view = RPSystemBroadcastPickerView(frame: CGRect(x: 0, y: 0, width: 64, height: 64))
        view.preferredExtension = Bundle.main.bundleIdentifier.map { $0 + ".Broadcast" }
        view.showsMicrophoneButton = false
        return view
    }
    func updateUIView(_ view: RPSystemBroadcastPickerView, context: Context) {}
}

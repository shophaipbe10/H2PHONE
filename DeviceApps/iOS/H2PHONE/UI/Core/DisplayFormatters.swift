import Foundation

extension Date {
    var h2Text: String {
        formatted(.dateTime.day().month().year().hour().minute().locale(Locale(identifier: "vi_VN")))
    }
}

extension Int64 {
    var h2Size: String { ByteCountFormatter.string(fromByteCount: self, countStyle: .file) }
}

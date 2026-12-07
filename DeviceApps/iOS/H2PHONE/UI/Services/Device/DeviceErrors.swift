import Foundation

enum DeviceServiceError: LocalizedError {
    case unavailable
    case missingProfileConfiguration
    case nativeFailure(String)

    var errorDescription: String? {
        switch self {
        case .unavailable:
            return "Chưa khả dụng: chưa kết nối dịch vụ backup, reset và khôi phục trên thiết bị."
        case .missingProfileConfiguration:
            return "Profile cũ không có đủ cấu hình để kích hoạt lại."
        case .nativeFailure(let message):
            return message
        }
    }
}

import Foundation

enum H2Message {
    static func from(_ error: Error) -> String {
        if let serviceError = error as? DeviceServiceError,
           let message = serviceError.errorDescription,
           !message.isEmpty {
            return message
        }
        if let localizedError = error as? LocalizedError,
           let message = localizedError.errorDescription,
           !message.isEmpty {
            return message
        }
        let object = error as AnyObject
        guard let foundationObject = object as? NSObject else {
            return "Lỗi native không xác định."
        }
        guard foundationObject.isKind(of: NSError.self), let nsError = foundationObject as? NSError else {
            return "Lỗi native không hợp lệ (\(String(describing: type(of: foundationObject))))."
        }
        if let message = nsError.userInfo[NSLocalizedDescriptionKey] as? String, !message.isEmpty {
            return message
        }
        return "\(nsError.domain) (\(nsError.code))"
    }
}

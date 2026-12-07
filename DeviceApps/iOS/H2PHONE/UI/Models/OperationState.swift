enum OperationState: Equatable {
    case idle
    case loading(String)
    case success(String)
    case error(String)
    case unavailable(String)
}

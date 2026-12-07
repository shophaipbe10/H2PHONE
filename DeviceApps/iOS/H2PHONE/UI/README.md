# H2 SwiftUI

`UI/` chứa giao diện H2 viết bằng SwiftUI cho iOS 16+. Target Theos `H2` biên dịch các file này và H2AppDelegate mở `RootView` thông qua `UIHostingController`; controller UIKit cũ vẫn được giữ làm mã tương thích trong repository.

## Cấu trúc

- `App/`: điểm vào ứng dụng `Application`.
- `Models/`: model Profile, ứng dụng mục tiêu và trạng thái thao tác.
- `Core/`: store dùng chung và design system.
- `Services/`: giao thức thiết bị, implementation native cho target Theos và service không khả dụng an toàn cho preview.
- `Features/`: Dashboard, lịch sử Profile, ứng dụng mục tiêu và các sheet thao tác.
- `Preview/`: dữ liệu mẫu dành cho preview giao diện.

## Build

Trên macOS có Xcode và XcodeGen:

```sh
xcodegen generate
xcodebuild -project H2.xcodeproj -scheme H2 -destination 'generic/platform=iOS Simulator' CODE_SIGNING_ALLOWED=NO build
```

Để chạy trên iPhone XS iOS 16.1, cần provisioning/signing thích hợp. Máy Windows hiện tại không có Xcode nên chưa kiểm thử build hay thiết bị.

## Dữ liệu và tích hợp

SwiftUI preview dùng dữ liệu mẫu nằm hoàn toàn trong `#if DEBUG` và `UnavailableDeviceService`, không giả lập thành công cho thao tác thiết bị. `H2Store` vẫn mặc định dùng danh sách rỗng; dữ liệu mẫu chỉ được truyền trực tiếp bởi `RootView_Previews` và không trở thành runtime mặc định. Target Theos dùng `InstalledAppDeviceService` cùng native bridges cho khám phá app, đổi/khôi phục profile và backup dữ liệu. Backup chỉ áp dụng cho app đủ điều kiện được chọn; snapshot gồm container chính và App Group, loại `Library/Caches`, `tmp` và metadata iOS, không gồm extension mới hay Keychain toàn hệ thống. Snapshot được kiểm tra bằng manifest trước khi dữ liệu bị dọn hoặc khôi phục. Kênh Windows C# có thể được tích hợp riêng sau này.

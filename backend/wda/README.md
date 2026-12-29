# H2iOS Agent — source WDA để build IPA

Source native đầy đủ nằm trong [`WebDriverAgent/`](WebDriverAgent). Bản này dựa trên **Appium WebDriverAgent v16.15.3**, commit `02cb92f0e93c8b021443bcbb8eeb80932c113220`. Các thông tin gốc và file đã sửa được ghi trong [`upstream.json`](upstream.json); giữ nguyên [`LICENSE`](WebDriverAgent/LICENSE) của upstream.

## Phần custom hiện có

- Tên hiển thị sau đóng gói: **H2iOS Agent**.
- Bundle test mặc định: `com.haivippow.h2ios.WebDriverAgentRunner`.
- Bundle cài lên iPhone: `com.haivippow.h2ios.WebDriverAgentRunner.xctrunner`.
- Giữ tên executable `WebDriverAgentRunner-Runner` và plugin `WebDriverAgentRunner.xctest` để tương thích launcher XCTest của backend.
- `/status` thêm `build.agentName`, `build.agentVersion`, `build.upstreamVersion` để phân biệt IPA custom.
- Script tạo IPA cho **iPhone/iPad iOS 17+**, bỏ các framework XCTest nhúng để dùng XCTest từ developer image trên thiết bị. WDA vẫn dùng cổng 8100; backend chuyển tiếp qua USB.

## Về “Automation Running”

**Source này chưa ẩn được thông báo “Automation Running” trên màn hình iPhone.** Đây là lớp hiển thị của iOS/XCTest, không phải giao diện do IPA WDA tự vẽ. Custom tên, bundle hay các hàm WDA không đồng nghĩa tắt được lớp này. Build manifest ghi `automationOverlayHidden: false`; không có tùy chọn ẩn giả.

Appium ghi nhận đây là [giới hạn của XCTest trên thiết bị thật](https://github.com/appium/appium-xcuitest-driver/blob/master/docs/troubleshooting/index.md). Source này không thêm entitlement riêng của Apple và không thay đổi bảo vệ chữ ký iOS. Có thể tiếp tục phát triển fork này, nhưng phải xác nhận giải pháp trên đúng iOS trước khi công bố là đã ẩn được thông báo.

## Build trên Windows qua GitHub Actions

Workflow [`Build H2iOS WDA`](../../.github/workflows/build-wda.yml) chỉ cấp runner macOS khi repository thuộc tài khoản **shophaipbe10**. Đồng bộ `backend/wda/` và `.github/workflows/build-wda.yml` sang repo build rồi push; ở repo nguồn của `haivippow`, job build được bỏ qua.

1. Push source lên repo build của `shophaipbe10`, mở tab **Actions** của repo đó và chọn job **Build H2iOS WDA**.
2. Khi job thành công, tải artifact **H2iOS-WDA-unsigned**.
3. Giải nén để lấy `H2iOS-WDA-unsigned.ipa` và `build-manifest.json`.
4. Ký lại IPA bằng chứng chỉ và provisioning profile hợp lệ trước khi cài lên iPhone.

IPA từ workflow **chưa ký**, chưa thể cài trực tiếp. Workflow không cần Apple ID, mật khẩu, P12 hoặc provisioning profile. Có thêm `workflow_dispatch` để chạy thủ công khi workflow đã có trên nhánh mặc định của GitHub.

## Build unsigned trên Mac

Cần macOS, **Xcode đầy đủ** với iPhoneOS SDK và Python 3.10+. Nếu dùng cùng máy cho backend Python thì dùng Python 3.13 như môi trường chính. Chọn Xcode bằng `xcode-select` và hoàn tất thiết lập Xcode trước khi build.

Từ thư mục gốc repo:

```bash
python3 backend/wda/build.py --unsigned
```

Kết quả: `backend/wda/out/H2iOS-WDA-unsigned.ipa`. Chứng chỉ và profile phải được thêm khi ký lại. Không cần cắm iPhone để tạo bản unsigned.

## Build và ký trên Mac có Apple Development

Đăng nhập Apple Developer trong Xcode, có signing identity trong Keychain và quyền tạo profile cho bundle/device cần cài. Thay các giá trị ví dụ bằng Team ID và bundle của bạn:

```bash
python3 backend/wda/build.py \
  --team ABCDE12345 \
  --bundle-id com.yourteam.h2ios.WebDriverAgentRunner \
  --identity 'Apple Development' \
  --allow-provisioning
```

Xcode tạo profile/ký bằng account đã cấu hình trên Mac. Script lấy entitlements của runner đã ký, chuẩn bị gói iOS 17+, ký lại các thành phần từ trong ra ngoài rồi kiểm tra chữ ký. Kết quả: `backend/wda/out/H2iOS-WDA.ipa`.

Không nhập mật khẩu Apple ID vào source hoặc GitHub workflow. Không commit `.p12`, `.mobileprovision` hay IPA. `--allow-provisioning` chỉ dùng khi bạn muốn Xcode truy cập dịch vụ provisioning để chuẩn bị profile.

## Đổi cấu hình và sửa native source

```bash
python3 backend/wda/build.py --unsigned \
  --bundle-id com.yourteam.h2ios.WebDriverAgentRunner \
  --display-name 'H2iOS Agent'
```

`--bundle-id` là bundle **gốc**, không thêm `.xctrunner`. Script cấu hình trên bản sao tạm thời, không sửa ngược source đã commit.

Các điểm bắt đầu:

- [`WebDriverAgentRunner/UITestingUITests.m`](WebDriverAgent/WebDriverAgentRunner/UITestingUITests.m): test entry point và vòng đời HTTP server.
- [`FBSessionCommands.m`](WebDriverAgent/WebDriverAgentLib/Commands/FBSessionCommands.m): tạo/hủy session và `/status`.
- [`FBConfiguration.m`](WebDriverAgent/WebDriverAgentLib/Utilities/FBConfiguration.m): cấu hình WDA/XCTest.
- [`WebDriverAgent.xcodeproj`](WebDriverAgent/WebDriverAgent.xcodeproj): project có thể mở bằng Xcode để sửa/debug.

## Dùng IPA custom với H2iOS Rust

Sau khi ký và cài lên iPhone, mở Developer Mode, trust developer và giữ máy mở khóa cho lần khởi chạy đầu. Với bundle mặc định, launcher tự nhận qua tên `WebDriverAgent` trong bundle/executable. Nếu có nhiều bản WDA hoặc dùng bundle riêng, chọn chính xác bundle **đã cài**:

```powershell
$env:H2IOS_WDA_BUNDLE_ID = 'com.yourteam.h2ios.WebDriverAgentRunner.xctrunner'
.\target\release\h2ios-desktop.exe
```

Backend tự chuẩn bị phiên CoreDevice và khởi chạy runner; **chỉ mở icon IPA không thay thế việc khởi chạy XCTest**. Nếu công cụ ký lại đổi bundle ID, đặt `H2IOS_WDA_BUNDLE_ID` theo giá trị thực tế sau khi ký.

## Kiểm tra source/build tooling

Các bước này chạy được trên Windows, không biên dịch Objective-C:

```powershell
python backend/wda/build.py --check
python backend/wda/build.py --unsigned --plan
python -m unittest discover -s backend/wda/tests -v
```

`--check` chỉ xác nhận đầu vào; `--plan` chỉ in lệnh. Unit tests dùng gói fixture để kiểm tra cấu trúc IPA, lựa chọn signing và xử lý framework. Chúng không chứng minh IPA đã chạy được trên iPhone. Build Xcode thực tế do workflow/macOS kiểm tra; chữ ký, thao tác WDA và lớp “Automation Running” cần kiểm tra trên thiết bị thật.

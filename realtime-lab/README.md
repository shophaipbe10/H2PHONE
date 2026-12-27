# H2 Realtime Lab

Folder thử riêng: **xem màn hình USB và thử kéo đồng bộ nhiều iPhone**.
Windows host: Rust + WebView2. iPhone: app SwiftUI, ReplayKit + VideoToolbox H.264,
và XCTest runner. Không dùng đường CoreDevice HID trong folder này.

**Trạng thái quan trọng:** tiếp tục một contact qua nhiều request XCTest là
thử nghiệm private API, chưa được xác nhận trên iPhone thật. Backend/runner không
tự chuyển thành swipe sau khi nhả chuột. UI ghi rõ thử nghiệm; RPC thành công chỉ
xác nhận daemon đã nhận thao tác, không chứng minh iOS giữ contact. Bảng test
trong app ghi nhận `UITouch` thật để kiểm chứng.

## Chạy EXE trên Windows

Mở `run.bat` trong **folder này**. Nó đọc `dist/current-exe.txt` để chạy đúng EXE
mới nhất. EXE có tên `dist/H2RealtimeLab-<hash>.exe` để build tiếp khi bản cũ đang
mở; chưa ký Authenticode. Cần Windows 10/11 x64, WebView2 Runtime
và Apple Mobile Device USB driver/service. `libusb0` không được tự cài hay thay
driver Apple. EXE không cần Node.js hoặc Python để chạy.

Để tự build: Rust stable + Visual Studio C++ Build Tools + Windows SDK, rồi chạy:

```powershell
./build.ps1
```

Host tự tìm thiết bị **USB**, tự nhận video khi broadcast đang hoạt động, thử
khởi động H2LabRunner đã cài và tự nối lại sau ngắt USB. Mỗi máy có queue/RPC
riêng, không chờ tất cả máy hoàn thành MOVE. Chỉ MOVE chưa gửi liền kề trong cùng
gesture được gộp; DOWN/UP giữ thứ tự. Không tự phát lại touch sau lỗi transport.

## Build IPA trên macOS / GitHub Actions

Source iOS ở `ios/`. Cần Xcode và XcodeGen:

```bash
brew install xcodegen
cd ios
bash build-unsigned.sh
```

Kết quả:

- `ios/build/export/H2Lab-unsigned.ipa`: app và broadcast extension.
- `ios/build/export/H2LabRunner-Runner-unsigned.ipa`: XCTest runner.

IPA unsigned cần ký/provision phù hợp trước khi cài. Cần ký cả app extension,
XCTest runner và các framework/dylib nhúng. Giữ bundle ID của broadcast extension
bằng bundle ID app chính + `.Broadcast` để picker tìm đúng extension.

Build signed bằng Xcode: chạy `xcodegen generate` trong `ios`, mở
`H2Lab.xcodeproj`, chọn team và bundle IDs của bạn cho cả ba targets. Bật Developer
Mode và chuẩn bị DDI phù hợp trên thiết bị cho XCTest. Folder này **chưa có bộ tự
tải/mount DDI hoặc trình ký IPA**, không lấy file DDI `.enc` từ phần mềm khác.

Workflow **H2 Realtime Lab - EXE and unsigned IPAs** ở
`../.github/workflows/realtime-lab.yml` có `workflow_dispatch` để build EXE trên
Windows và hai IPA unsigned trên macOS. Chưa push hoặc chạy workflow từ máy này.
Windows hiện tại không có Xcode nên chưa compile/kiểm thử phần iOS tại đây.

Runner được tìm theo executable `H2LabRunner-Runner`. Nếu có nhiều runner đã cài,
có thể chỉ định bundle ID thực tế sau khi ký:

```powershell
$env:H2LAB_RUNNER_BUNDLE = 'bundle.id.runner.xctrunner'
./run.bat
```

## Test hai iPhone

1. Ký/cài hai IPA lên mỗi máy; mở khóa, Trust máy tính và chuẩn bị Developer Mode/DDI.
2. Mở H2 Lab trên từng iPhone, nhấn biểu tượng broadcast, chọn **H2 Lab Screen**
   và xác nhận bắt đầu. Mở **Bảng test kéo realtime** trong app.
3. Mở EXE, chờ mỗi máy có hình và dòng `XCTest sẵn sàng`. Lỗi runner được hiện
   trực tiếp trên card; có hình không đồng nghĩa runner đã hoạt động.
4. Chọn hai máy, bật **Bật thử kéo XCTest**, kéo trên một canvas và giữ chuột.
   Xem trực tiếp iPhone: Contact phải giữ 1 và MOVE tăng trong lúc chuột chưa nhả.
   Nếu chỉ RPC tăng mà hình không đi theo, hoặc xuất hiện nhiều DOWN/UP, đánh dấu
   continuation **không đạt** trên iOS đó; không coi là realtime thành công.
5. Nhả chuột: MOVE cuối phải tới đúng điểm rồi UP một lần. Thử blur cửa sổ và
   rút cáp: runner có watchdog 800 ms để thử nhả contact. Private API có thể từ
   chối cả cleanup; nếu contact không được nhả, dừng test runner trên thiết bị.

Chỉ thao tác trên máy/app test do bạn quản lý. So sánh chuyển động thực tế của
hai iPhone và hình PC riêng. Queue/RPC ms trên card không phải độ trễ end-to-end.

## Giao thức nhỏ cho bản thử

- iPhone loopback TCP `12005`: video. 4 byte BE độ dài, sau đó header 20 byte:
  `version:u8=1, key:u8, rotation:u8(0..3), reserved:u8=0, width:u32BE,
  height:u32BE, pts_us:u64BE`, tiếp theo là một H.264 Annex-B access unit.
  Mỗi IDR kèm SPS/PPS. Gửi byte `0x01` về cùng socket để yêu cầu keyframe.
- iPhone loopback TCP `12004`: HTTP/1.1 POST `/rpc`, JSON-RPC `lab.status`,
  `lab.touch`, `lab.release`. Touch gồm `phase`, `gesture`, `sequence`, `x/y`
  chuẩn hóa, `rotation`, `sampleTimeUs` (để đối chiếu, chưa đồng bộ clock iPhone).
- EXE bind random port trên `127.0.0.1`, nhúng HTML/CSS/JS trong binary. REST/WS
  cần capability theo phiên; WS kiểm tra Origin. Không mở port desktop ra LAN.
- Video không chuyển mã trên PC. WebCodecs giải mã, canvas vẽ frame decoded mới
  nhất. Khi bỏ encoded frames, chờ/yêu cầu IDR, không phát delta mất tham chiếu.

Video 30 FPS, cạnh dài tối đa 1280 px, bitrate mục tiêu 3 Mbps, realtime encoder,
không frame reordering; giới hạn backlog trước encode. Không đảm bảo mọi iPhone
hiển thị cùng thời điểm. Bản thử chưa có audio, workflow hay tính năng quản lý khác.

## Kiểm tra source

```powershell
cargo test --locked
cargo clippy --locked --all-targets -- -D warnings
node --check web/app.js
```

`run.bat --smoke --no-discovery` kiểm tra khởi tạo WebView2 và tải
UI nhúng trong cửa sổ ẩn, rồi tự thoát; không tìm hay điều khiển iPhone.
`tests/ui_smoke.py --exe dist/H2RealtimeLab-<hash>.exe` kiểm tra UI với hai máy giả lập
và H.264 test pattern thật (cần Playwright/PyAV/numpy trong môi trường test).

Tests dùng fake RPC có socket bị chặn để xác nhận queue độc lập, MOVE cuối trước
UP, đọc HTTP phân mảnh và kiểm tra quyền truy cập local API. Chúng không xác nhận
XCTest continuation hoặc hiệu năng USB/iPhone.

Tham khảo: [idevice](https://github.com/jkcoxson/idevice),
[DeviceKit](https://github.com/aantr/devicekit-ios),
[DeviceKit H264](https://github.com/mobile-next/devicekit-ios-h264),
[XDeviceBridge](https://github.com/scrctl/XDeviceBridge).
Source lab iOS được viết riêng; không sao chép source FSL của DeviceKit. Dependency
Rust `idevice` dùng MIT, ghim commit trong Cargo.toml/Cargo.lock. Lab tuân theo
GPL-3.0-only của repository; xem `LICENSE` và `THIRD_PARTY_NOTICES.md`.
`build.ps1` gom notices từ dependency đã resolve vào `dist/licenses/`.

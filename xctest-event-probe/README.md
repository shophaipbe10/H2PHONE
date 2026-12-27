# XCTest Event Synthesis — feasibility probe

Prototype nhỏ, độc lập với `native-engine-lab` và `realtime-lab`. **Đã build hai IPA unsigned trên GitHub Actions; chưa chạy thử trên iPhone bởi agent.** Không chứa HID/CoreDevice touch, WDA server, ReplayKit, video decoder hay dispatch nhiều máy. Không nhận diện đây là giải pháp realtime trước khi có kết quả từ app nhận touch.

## Chạy trên Windows sau khi cài IPA

1. Cài **cả H2EventProbe và H2EventProbeRunner đã ký**, mở khóa iPhone, Trust và bật Developer Mode. Đóng phần mềm điều khiển/chiếu USB cũ.
2. Mở `run-xctest-event-probe.bat` ở thư mục gốc H2iOS. Bản hiện tại mở GUI, không còn dấu `probe>`.
3. Bấm **Tìm iPhone**, chọn **một máy**, bấm **Kết nối**. Helper Rust tìm runner qua `CFBundleExecutable`, khởi động test plan bằng idevice và mở proxy USB port tự chọn. Không gửi touch trong bước tìm/kết nối.
4. Khi runner sẵn sàng: bấm **Mở app test**. Nếu công cụ ký đã đổi bundle ID và nút này báo lỗi, mở H2 Event Probe trực tiếp trên iPhone rồi dùng **Đọc contact**.
5. **Xóa số đếm → Mẫu chuẩn** để kiểm tra baseline trước. Sau đó xóa số đếm và kéo/đổi hướng trong bảng tọa độ trên PC; đọc bộ đếm **Touch thật** và nhìn màn hình iPhone.

GUI chỉ gửi contact khi bạn kéo, hoặc gesture baseline khi bạn bấm Mẫu chuẩn. Bảng tọa độ không phải video màn hình iPhone. Helper không mở Universal HID/Indigo, không cài driver hoặc IPA. Sau lỗi synthesis phải dừng/restart runner, không tự retry gesture. Client dòng lệnh cũ vẫn có tại `probe_client.py` nếu cần các bước kiểm chứng rời.

Build helper Windows: `powershell -ExecutionPolicy Bypass -File xctest-event-probe/build-windows.ps1`. Build không launch hay test điện thoại. Log host: `xctest-event-probe/dist/probe-host.log`; request/response của GUI: `gui-*.jsonl` trong cùng thư mục. Đóng GUI yêu cầu dừng host/runner do host sở hữu; một runner đã chạy từ trước được dùng lại, không coi là runner do helper sở hữu.

## Điều đã tìm được

1. WDA hiện tại xây dựng đường sự kiện rồi gọi `XCUIDevice.eventSynthesizer` / `synthesizeEvent:completion:`. Đây là đường gửi khác với lời gọi daemon trực tiếp mà runner H2 cũ đã thử. Đổi đường gửi chưa chứng minh contact có thể tiếp tục giữa hai record.
2. `XCPointerEventPath` có các event theo offset, index, pointerEvents và trạng thái immutable. Các header đã đọc không cung cấp bằng chứng về một API append/continue contact đang thực thi qua request mạng. Header mới nhất liên quan SDK 26.4; không suy diễn sang iOS 18.5.
3. `XCTRunnerDaemonSession`, testmanagerd và DTX cung cấp phiên/transport/test orchestration. Có chúng không có nghĩa có streaming touch.
4. Prototype H2 trước đã loại fresh DOWN khỏi suffix và giữ index 0; người dùng quan sát DOWN/UP nhưng MOVE bằng 0. Do vậy không lặp lại thử nghiệm đó rồi báo thành công. Bản mới thêm control baseline, runtime inspection, đường eventSynthesizer và telemetry UIKit để đối chiếu có căn cứ.

Nguồn đã đọc:

- [WDA FBXCTestDaemonsProxy.m](https://github.com/appium/WebDriverAgent/blob/master/WebDriverAgentLib/Utilities/FBXCTestDaemonsProxy.m): synthesizeEventWithRecord gọi eventSynthesizer.
- [WDA FBW3CActionsSynthesizer.m](https://github.com/appium/WebDriverAgent/blob/master/WebDriverAgentLib/Utilities/FBW3CActionsSynthesizer.m): xây dựng pointer paths từ action chain.
- [WDA XCPointerEventPath.h](https://github.com/appium/WebDriverAgent/blob/master/PrivateHeaders/XCTest/XCPointerEventPath.h) và [XCTRunnerDaemonSession.h](https://github.com/appium/WebDriverAgent/blob/master/PrivateHeaders/XCTest/XCTRunnerDaemonSession.h): chỉ danh sách API, không phải bảo đảm semantics.
- [idevice XCTest](https://github.com/jkcoxson/idevice/tree/master/idevice/src/services/dvt/xctest): orchestration, selectors và phiên DTX. Bản local được đọc có `dtx_services.rs` và `mod.rs`.
- [go-ios testmanagerd](https://github.com/danielpaulus/go-ios/tree/main/ios/testmanagerd): RunTestWithConfig, session/capabilities/DTX.
- [pymobiledevice3 xcuitest](https://github.com/doronz88/pymobiledevice3/blob/master/pymobiledevice3/services/dvt/testmanaged/xcuitest.py): test runner orchestration. Không tìm được bằng chứng contact continuation từ phần launcher đã khảo sát.

Không sao chép implementation của các dự án này. API declarations và thiết kế adapter trong prototype được viết riêng. Dùng private API trong một XCTest runner đã ký hợp lệ; không thay pairing/signing của iOS.

## Hai sản phẩm nhỏ

- `H2EventProbe.app`: UIView toàn màn hình ghi **callbacks UIKit thực tế**, đánh ID cục bộ cho từng UITouch, thống kê DOWN/MOVE/UP/CANCEL và active contacts. Quan sát qua HTTP loopback port **12017**.
- `H2EventProbeRunner-Runner.app`: UI-test runner cung cấp HTTP loopback port **12016**, chỉ gửi synthesis khi người dùng gọi. Không launch app hay phát touch tự động khi testServe khởi động.

Runner đọc app receiver qua loopback, không dùng video hoặc snapshot để đo contact. Đây là prototype một máy, portrait. Các API inspect/callback được kiểm tra runtime; không có fallback đoán signature.

## Ba phép đối chiếu

1. **baseline**: một record hoàn chỉnh, đi lên rồi quay lại rồi UP trong 650 ms. Đây là control để xác nhận event engine và receiver hoạt động. Không phải realtime.
2. **fresh-suffix**: giống giả thuyết cũ, index 0 qua các record mới; loại event DOWN khỏi MOVE/UP bằng KVC. Rủi ro private layout được báo lỗi, không âm thầm chuyển sang swipe. Đây là thí nghiệm có thể thất bại.
3. **retained-suffix**: giữ cùng đối tượng path trong runner, chỉ gửi suffix mới sau khi callback trước xong. Không mutate một record đang thực thi; không phát lại toàn bộ đường cũ. Việc đối tượng path giữ nguyên cũng **không** chứng minh daemon duy trì contact.

Mọi phản hồi chỉ có `submitted`/`requestedHeld`, không gán nhãn thành công realtime. Lỗi hoặc timeout synthesis khóa phiên cho tới khi restart runner; không tự retry gesture. Nếu người dùng bỏ request khi contact đang yêu cầu giữ, watchdog sau 3 giây thực hiện tối đa một lần thử UP. Đây là cleanup attempt, không xác nhận ngón đã nhấc. Dừng runner bằng launcher khi còn trạng thái không chắc chắn.

## Tiêu chí quyết định có đi tiếp không

Sau baseline phải có DOWN=1, MOVE>0, UP=1, active=0. Nếu baseline cũng thất bại, chưa kết luận được về continuation.

Sau reset, gửi DOWN rồi chờ 200–500 ms và observe: active phải là 1, DOWN=1, UP=CANCEL=0. Sau MOVE và MOVE đổi hướng: MOVE tăng, active vẫn 1, mọi sample thuộc **cùng contact**, không có DOWN mới và không UP sớm. Sau UP: active=0, UP tăng đúng một. Phải đọc số liệu receiver trên điện thoại, không chỉ callback synthesis.

Nếu một record tự sinh UP/cancel hoặc suffix MOVE không tới UIView, ghi **continuation unsupported for tested runtime/variant** và dừng mở rộng UI/multidevice. Không tăng số IPA hay ghép nhiều swipe để giả Live Touch.

## Build (cần macOS/Xcode)

```sh
cd xctest-event-probe/ios
bash build.sh
```

Cần XcodeGen và Xcode. `build.sh` chỉ build-for-testing và export hai IPA unsigned; không chạy test/install. Người dùng cần ký app và runner, bật Developer Mode, dùng developer services/DDI tương thích. Build đã thành công trên [GitHub Actions run 52175130052](https://github.com/shophaipbe10/H2PHONE/actions/runs/52175130052).

Có workflow `.github/workflows/xctest-event-probe.yml` để build trên macOS của GitHub, nhánh `codex/realtime-lab` trong repo `shophaipbe10/H2PHONE`.

## Người dùng chạy trên một iPhone

1. Đóng phần mềm đang điều khiển điện thoại. Ký/cài app và runner; khởi động test plan qua Xcode hoặc launcher XCTest trên Windows. Bundle app mặc định `dev.h2phone.eventprobe`; runner thường `dev.h2phone.eventprobe.runner.xctrunner`. Nếu đổi identifier khi ký, phải sửa target bundle trong ProbeRunner.swift tương ứng.
2. `go-ios runwda` có thể launch một runner tùy biến qua `--bundleid`, `--testrunnerbundleid`, `--xctestconfig`; đây chỉ là tên lệnh launcher, không có WDA HTTP server trong prototype. Các giá trị phải lấy từ Info.plist và tên `.xctest` đã build, không dùng WDA mặc định. iOS 17+ có thể cần tunnel theo phiên bản launcher. Không tự chạy lệnh này trong session phát triển.
3. Forward port runner qua USB, ví dụ `ios --udid=<UDID> forward 12016 12016`. Không cần forward port 12017 vì runner truy cập receiver ngay trên iPhone.
4. Nếu dùng client dòng lệnh thủ công: `python xctest-event-probe/probe_client.py`. GUI hiện tại đã tự làm bước launch/forward ở trên; không mở thêm một launcher khác vào cùng máy. Đây là prototype một máy; chưa có kéo đồng bộ nhiều máy như native-engine.
5. `caps` → `prepare` → `reset` → `baseline`. Sau đó `reset`, nhập `down 0.5 0.65`, chờ ngắn, `observe`, `move 0.5 0.4`, `move 0.5 0.7`, `up`, `observe`. Nếu watchdog quá 3 giây thì phải bắt đầu lại contact. Dùng `mode retained-suffix` trước DOWN để so biến thể thứ hai. Không chạy hai mode chồng contact.

Logs request/receiver response nằm trong `xctest-event-probe/dist/probe-*.jsonl`. Chưa có số liệu thực nghiệm mới và chưa tuyên bố hỗ trợ Live Touch.

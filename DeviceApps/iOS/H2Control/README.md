# H2Control

## Capture/input backend

The original in-process IOSurface/ImageIO implementation has been removed.
Capture runs through a separately packaged upstream IcliKit worker pinned to
commit `bd25a1d08ce951e10ac4ee572f432550525bd353`, so a private capture failure
cannot terminate the HTTP service. Attribution and the MIT license are kept in
`THIRD_PARTY_NOTICES.md` and `Vendor/IcliKit/LICENSE`.

Live control prefers WebRTC on the LAN. The daemon captures into a reusable
CoreVideo pixel-buffer pool and gives frames to native WebRTC, which handles
low-latency encoding, congestion control and UDP delivery to the browser.
Signaling uses `POST /webrtc/offer`; no STUN or TURN server is used, so this
mode is intended for a computer and iPhone on the same LAN.

H.264/WebSocket remains the automatic fallback. It uses one `H2VideoWorker` per WebSocket session: the iPhone
framebuffer is copied into a reusable CoreVideo pool, encoded as low-latency
H.264 by VideoToolbox and written directly into a pipe owned by the daemon.
The daemon forwards each AVCC access unit to `/video` immediately; there is no
temporary frame file or polling interval. The test UI decodes those frames with
WebCodecs and draws them directly to a canvas. `/screen.jpg` remains diagnostic
only and is not used by the live view.

Both live transports scale the long edge to at most 1280 pixels. The fallback keeps only
one VideoToolbox frame in flight and drops stale decoder frames until the next
key frame. This deliberately favors current screen state over queued smooth
playback, which prevents control latency from growing during fast movement.

Gói điều khiển iOS độc lập, không được đóng chung với `DeviceApps/iOS/H2PHONE` (H2PHONE backup/proxy).

## Bản thử nghiệm 0.1

- Daemon root lắng nghe HTTP cổng `29482` trên Wi-Fi LAN.
- `GET /health`: trạng thái và khả năng backend.
- `GET /screen.jpg`: ảnh JPEG hiện tại.
- `POST /tap` và `POST /swipe`: thao tác HID theo tọa độ chuẩn hóa `0...1`.
- `TestUI/index.html`: UI HTML độc lập, không liên quan Web chính.

Đây là transport thử nghiệm. Nó chưa có xác thực và chỉ nên dùng trong mạng LAN tin cậy. Sau khi xác nhận capture/HID hoạt động trên RootHide, thay JPEG polling bằng H.264/WebSocket.

## Test

1. Cài đúng gói RootHide hoặc rootless.
2. Mở `TestUI/index.html` bằng Chrome/Edge trên máy tính.
3. Nhập IP LAN của iPhone rồi nhấn **Kết nối**.
4. Nếu lỗi, đọc `/var/tmp/h2control.log` trên iPhone.

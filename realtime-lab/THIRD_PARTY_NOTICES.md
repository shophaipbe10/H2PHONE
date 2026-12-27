# Third-party notices

This experimental application is part of H2iOS and is distributed under the
repository's GPL-3.0-only license (see `../LICENSE`).

Rust dependencies are resolved in `Cargo.lock`; retain their license notices
when distributing a compiled package. The primary direct dependencies include:

| Component | Source | Declared license |
| --- | --- | --- |
| idevice | https://github.com/jkcoxson/idevice | MIT |
| wry | https://github.com/tauri-apps/wry | Apache-2.0 OR MIT |
| tao | https://github.com/tauri-apps/tao | Apache-2.0 OR MIT |
| tokio | https://github.com/tokio-rs/tokio | MIT |
| axum | https://github.com/tokio-rs/axum | MIT |
| serde / serde_json | https://github.com/serde-rs | Apache-2.0 OR MIT |

The new Swift app, broadcast extension and experimental XCTest RPC service were
written for this lab. DeviceKit repositories were studied as protocol/API and
architecture references; their FSL-1.1 source has not been vendored into this lab.
The upstream source snapshots remain separately under the ignored
`build/native-references` directory for research. Apple SDKs, code-signing and
WebView2 Runtime have their own applicable distribution terms.

# H2PHONE iOS

Native iPhone controller and isolated API test tweak for iPhone XS on iOS 16.1 with Dopamine rootless. This component is the device-side iOS package in the H2PHONE monorepo and remains independent of Android Core.

## Modules

- `App/`: UIKit controller with Dashboard, installed user app selection, Profiles, Fake ON/OFF, Restore Original, Debug Logs, and selected-app data snapshots for profile changes.
- `Tweak/`: Logos hook, loaded in UIKit apps with a per-app allowlist check before returning fake values.
- `UI/`: SwiftUI screens, state, models, and application services.
- `App/H2ConfigManager.*`: file-based Config Manager shared with the tweak.
- `TunnelDaemon/`: privileged daemon used by the full-device TUN proxy workflow.
- `Scripts/`: local structure verification.
- `docs/`: build, installation, and architecture notes.

See [docs/capability-matrix.md](docs/capability-matrix.md) for the complete implemented/partial/not-implemented coverage matrix and known limits.

The shipping proxy path is TUN-only; app-to-`H2TunnelDaemon` XPC remains required.

New privileged or jailbreak-dependent features must follow the [diagnostic logging guidelines](docs/diagnostics-guidelines.md): phase-by-phase `INFO/PASS/FAIL` traces, safe redaction, a short UI error, and a copyable technical log.

The tweak changes values returned inside selected apps for `UIDevice.name`, `model`, `systemVersion`, and `identifierForVendor`. It also covers `NSProcessInfo` OS version, `sysctlbyname` model/board/iOS version, `uname` machine, and selected MobileGestalt answers (`HardwareModel`, `ProductType`, `ProductVersion`). Fake OFF and unselected apps call the original methods. No target app is selected by default. It never writes hardware identifiers or system settings. Tagged releases provide separate Sileo packages for standard Dopamine rootless and RootHide.

Profiles include iPhone 13 Pro Max (iOS 17.7), 14 Pro Max (iOS 17.6), 15 Pro Max (iOS 18.0), and 16 Pro Max (iOS 18.1). Each profile returns its matching model identifier through `sysctlbyname("hw.machine")` and `uname` inside selected apps. Fake OFF returns the original API values. These values do not upgrade the actual iOS installation.

The expanded profile also covers common filesystem capacity, uptime/boot-time, thermal/Low Power Mode and CaptiveNetwork SSID/BSSID reads, plus additional browser Canvas, audio, font, codec/media, permissions/device and WebRTC host-candidate surfaces. These are partial API hooks, not changes to real storage, clocks, Wi-Fi, media hardware, public IP or WebKit. See the [capability matrix](docs/capability-matrix.md) for exact limits.

Safari appears in Test Apps and can be selected explicitly. The tweak attaches its `WKUserScript` to Safari's `WKWebViewConfiguration` before the web view is initialized; WebKit then transfers that document-start script to the separate WebContent process. It also applies the profile User-Agent to Safari loads while Fake is ON and restores the prior custom User-Agent after Fake is turned OFF. Both `navigator.userAgent` and the HTTP User-Agent header still require on-device verification.

Apps such as AIDA64 may read other APIs or cache results. Selecting an app does not guarantee that every value it displays changes. Verification is performed directly in selected target apps or with external diagnostic tools.

Version 0.1.10 adds selected-app hooks for IDFA (only when ATT already exposes a nonzero identifier), GPS coordinates (Hanoi), Vietnamese locale/time zone, Viettel carrier fields, LTE radio technology, battery level/state, and selected CoreMotion vectors. Public IP, IMEI, and full web fingerprinting are not spoofed by these hooks.

The Proxy tab accepts a DNS hostname or IPv4 address followed by a port, for example `proxy.example.com:8080`. It saves the hostname and resolves it to IPv4 on each connection before changing routes or DNS. IPv6-only proxies are unsupported. The Proxy tab uses a jailbreak-native root TUN. `H2TunnelDaemon` creates `utun`, bypasses the numeric IPv4 upstream proxy, installs split-default IPv4 routes, captures IPv6 into a non-forwarding sink, and runs the pinned `tun2proxy` userspace engine for IPv4 TCP with HTTP/SOCKS authentication and virtual DNS. IPv6 and unsupported UDP/QUIC fail closed instead of leaking through the physical interface. An unexpected engine exit keeps the routes blocked; only an explicit disconnect restores the original network routes.

Version 0.1.11 added synthetic primary/secondary IMEI responses for the MobileGestalt API inside selected apps, plus experimental JavaScript language/time-zone/User-Agent and Canvas readout overrides in selected apps' `WKWebView` pages. Earlier v0.1 packages included the H2DEV diagnostic app; it is removed from the v0.3 source and package.

Version 0.1.12 expanded the historical H2DEV diagnostic UI. This note is retained only as release history; H2DEV is not part of v0.3.

Version 0.1.12 also aligns `navigator.appVersion` with the selected iOS profile and sets the top-level WebKit request's User-Agent header. These affect values reported to websites, not the installed Safari/WebKit engine; a website can still detect iOS 16.1 through engine behavior.

The current source safely JSON-encodes profile-controlled User-Agent text before embedding it in JavaScript and installs the fingerprint script before `WKWebView` initialization so the first document can receive it at document start. It does not call `WKUserContentController` from inside the WebContent process or hook version-specific WebKit C++ internals.

Selected apps now consume one expanded profile for native model/OS identifiers, RAM/CPU, carrier, location and battery values. Native `UIScreen` geometry stays real so keyboards, safe areas and responsive layouts remain correct. Their `WKWebView` pages consume profile screen/DPR values only inside JavaScript, together with CPU/touch counts, WebGL identity, User-Agent, locale/time zone and Canvas output. These are API-level overrides only; actual hardware, resource limits, WebKit engine, TLS and public IP remain unchanged.

Full-process mode also overrides Darwin/kernel version, SystemVersion plist/bundle reads, legacy UIWebView User-Agent queries, common cached User-Agent keys, and mutable request User-Agent headers for selected processes. This intentionally exposes the fake OS version to Apple frameworks inside that process and can make WebKit/UIKit take incompatible code paths; the user accepted that stability risk. Native screen geometry remains the safety exception.

## Quick start

Build tagged releases with the macOS GitHub Actions workflow described in [docs/build-install.md](docs/build-install.md). Pushing `develop` alone does not run the release workflow; pushing a new `v*` tag does. Each GitHub Release contains:

- `com.h2phone.ios-rootless.deb` for standard Dopamine rootless.
- `com.h2phone.ios-roothide.deb` for RootHide.

Do not install the rootless package on RootHide. No Ubuntu/WSL build environment is required.

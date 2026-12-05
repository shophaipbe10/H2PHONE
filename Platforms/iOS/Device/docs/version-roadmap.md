# Version scope roadmap

Last updated: 2026-12-05

This file records the main product scope of each minor version line. Patch tags within a line contain fixes and refinements for that scope.

## v0.1 — Change Profile and Backup

Primary scope:

- Generate and activate coherent device profiles.
- Select installed applications for Fake Info.
- Backup & Clear selected eligible user-app data.
- Restore previous profiles and their saved app-data slots.
- Transaction staging, verification, rollback, and crash recovery.
- Profile history and per-app selection persistence.

Current implementation details are recorded in `docs/change-profile-backup-status.md`.

## v0.2 — System Wi-Fi Proxy

Primary scope:

- Apply HTTP/HTTPS or SOCKS5 proxy settings to the active Wi-Fi service.
- Optional proxy username/password.
- RootHide user-domain XPC and ordinary rootless system-domain XPC.
- Save and safely restore the previous Wi-Fi proxy dictionary.
- Single Connect/Disconnect proxy control in H2.
- XPC is the normal UI path; CLI code remains only as an internal fallback/diagnostic path.

The completed v0.2 baseline is tag `v0.2.49`. Current implementation details are recorded in `docs/system-wifi-proxy.md`.

## v0.3 — H2-only package

Primary scope:

- Remove the standalone DEV test application from source, build, installation, and package restart targets.
- Ship and operate through H2 only.
- Keep legacy DEV bundle IDs recognized only for migration and safety exclusions; never select or expose them as active target apps.
- Default new or missing configurations to no selected target applications.

Build composition for v0.3:

```text
H2 + Tweak + ProxyHelper
```

Historical design documents may still mention DEV because they describe earlier releases. Those references are historical and do not mean DEV is built in v0.3.

## v0.4.0 — iOS Control

Status: planned/in development. Do not treat the items below as completed until they are implemented and verified end to end.

Primary scope:

- Add iOS devices to the existing H2PHONE device-management flow alongside Android devices.
- Discover and connect to jailbroken iPhones over USB through `usbmuxd`.
- Add an authenticated Wi-Fi transport after pairing, with TLS, access control, request limits, and safe reconnect behavior.
- Use `Platforms/iOS/Core` for the host-side C# transport, commands, device state, and Server integration.
- Use `Platforms/iOS/Device/Agent` as the unprivileged on-device request boundary.
- Delegate narrowly scoped privileged operations from Agent to authenticated XPC helpers; do not expose a root network daemon.
- Define one versioned request/response protocol usable by both USB and Wi-Fi transports.
- Add an iOS control entry in Web with device status, connection state, supported commands, and per-command results.
- Keep Android and iOS control implementations separate behind the Server orchestration/API boundary.

Initial delivery order:

1. Finalize the request protocol and authentication contract.
2. Complete Agent lifecycle, packaging, and USB loopback transport.
3. Implement host-side `iOS.Core` discovery and command client.
4. Integrate iOS devices and commands into Server APIs and realtime updates.
5. Add the Web iOS control menu.
6. Add secure paired Wi-Fi transport and on-device verification.

Compatibility requirements:

- Keep `com.h2phone.*` bundle, package, preferences, notification, launchd, and Mach service identifiers unchanged.
- Keep the installed iOS application name and executable as `H2PHONE`.
- Do not weaken the existing Profile, Backup, Tweak, or System Wi-Fi Proxy security boundaries to support remote control.

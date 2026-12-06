# System Wi-Fi proxy status

Last updated: 2026-12-06

Completed baseline release: `v0.2.47`. The RootHide XPC apply path was confirmed working on-device before this UI cleanup release.

## Current visible behavior

- The Proxy screen starts `H2TunnelDaemon`, which routes IPv4 TCP through the configured authenticated HTTP/SOCKS proxy.
- Before TUN starts, H2PHONE restores any previously applied SystemConfiguration Wi-Fi proxy so the engine cannot loop through the legacy proxy path.
- The TUN requires a numeric IPv4 upstream, bypasses it before installing split-default IPv4 routes, captures IPv6 into a non-forwarding sink, virtualizes DNS, and fails IPv6 plus unsupported UDP/QUIC closed so apps fall back to proxied IPv4 TCP.
- The package depends on `network-cmds` because the root daemon uses its `route` and `ifconfig` tools. RootHide prefixes are discovered dynamically from the daemon executable path.
- The XPC and hidden CLI implementations remain recovery paths but are no longer the visible apply workflow.
- HTTP/HTTPS and SOCKS5 settings support host, port, and optional username/password. Username and password must either both be present or both be empty.

## Verified on Dopamine RootHide

The RootHide XPC path has been verified on a device:

- H2 connects to `com.h2phone.proxy-helper` in the user launchd domain.
- The helper receives requests with `uid=0` and `euid=0`.
- `SCPreferencesLock`, `SCPreferencesSetValue`, `SCPreferencesCommitChanges`, and `SCPreferencesApplyChanges` complete successfully.
- A successful apply request completed in approximately 0.02 seconds in the observed test.

## Launchd layout

RootHide and ordinary rootless packages intentionally use different static plist files. Do not modify packaged plist files with `sed`: Theos/RootHide may convert them to binary plists, and text replacement corrupts them.

### RootHide

- Launch domain: `user/501`
- Helper path: `/basebin/H2ProxyHelper`
- Packaged template: `layout/usr/share/h2phone/com.h2phone.proxy-helper.roothide.plist`
- The plist does not contain `UserName`.
- The helper is owned by root with mode `4755`, so a user-domain launch receives effective root privileges.
- The client first connects with `NSXPCConnection` options `0`.

### Rootless

- Launch domain: `system`
- Helper path: `/var/jb/usr/libexec/H2ProxyHelper`
- Packaged plist: `layout/Library/LaunchDaemons/com.h2phone.proxy-helper.plist`
- The plist contains `UserName=root`.
- The client uses `NSXPCConnectionPrivileged` if the user-domain service is unavailable.

## XPC authorization

The helper first accepts the signing identifiers `com.h2phone.app` and `H2PHONE`. RootHide may not expose a usable signing identifier through the audit token, so the restricted fallback requires both:

- effective client UID `501`; and
- an executable named `H2PHONE` inside `H2PHONE.app`.

Do not remove these checks or accept arbitrary user-domain clients because the helper has effective root privileges.

## Restore behavior

Before applying a proxy, the helper saves the original Wi-Fi proxy dictionary. The restore action writes that original dictionary back and marks the saved application configuration as disabled. If a proxy causes loss of connectivity, use **Disable and restore Wi-Fi**.

## Important files

- `UI/Features/ProxyView.swift`: UI and apply/restore workflow.
- `App/H2SystemWiFiProxyClient.m`: XPC client, domain selection, and retained CLI code.
- `ProxyHelper/main.m`: XPC authorization and SystemConfiguration changes.
- `layout/DEBIAN/postinst`: RootHide/rootless installation and launchd registration.
- `layout/Library/LaunchDaemons/com.h2phone.proxy-helper.plist`: rootless system-domain job.
- `layout/usr/share/h2phone/com.h2phone.proxy-helper.roothide.plist`: RootHide user-domain job.

## Security note

Proxy credentials are currently stored in the H2 proxy preferences plist as plain text. Avoid exposing that file in logs or support screenshots. A future hardening pass should move secrets to a protected credential store.

## TUN verification status

The ad-hoc NetworkExtension approach was removed after `nesessionmanager` rejected the embedded provider before its code ran. `H2TunnelDaemon` keeps the root-created utun descriptor open, attaches pinned `tun2proxy`, virtualizes DNS, and manages IPv4 proxy routes plus an IPv6 fail-closed sink. IPv6 processing is disabled. UDP/QUIC is intentionally fail-closed because an authenticated HTTP upstream cannot transport arbitrary UDP; apps are expected to fall back to TCP. If the engine exits unexpectedly after connection, routes remain blocked to prevent fallback to the physical IP. Only explicit disconnect removes the routes and closes utun.

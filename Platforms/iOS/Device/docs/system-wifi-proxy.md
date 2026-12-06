# Full-device TUN proxy

H2PHONE ships one active proxy implementation: app-to-`H2TunnelDaemon` XPC plus a jailbreak-native utun and pinned `tun2proxy` engine.

## Runtime flow

1. The Proxy screen validates and stores the endpoint and optional credentials.
2. `H2TunnelManager` connects to `com.h2phone.tunnel-daemon`.
3. The root daemon discovers the current upstream IPv4 route and installs a host bypass for the proxy server.
4. The daemon creates and configures utun, installs split-default IPv4 routes, and captures IPv6 into the non-forwarding tunnel.
5. `tun2proxy` handles IPv4 TCP and virtual DNS through the authenticated HTTP or SOCKS5 upstream.
6. IPv6 and unsupported UDP/QUIC fail closed instead of using the physical IP.

An unexpected engine exit keeps the fail-closed routes installed. Only an explicit disconnect removes the routes and restores ordinary networking.

## Packaging

- Rootless daemon: `/var/jb/usr/libexec/H2TunnelDaemon`, system launchd domain.
- RootHide daemon: `/basebin/H2TunnelDaemon`, user/501 launchd domain with setuid root.
- `network-cmds` supplies `route` and `ifconfig` until these operations are replaced with native routing sockets and ioctls.
- The installer detects RootHide from the installed TunnelDaemon path and starts the launchd job in the background so Sileo does not wait for daemon bootstrap.

The former SystemConfiguration Wi-Fi proxy helper and CLI fallback live only in the separate historical H2Phone-IOS repository and are not part of this source tree or package.

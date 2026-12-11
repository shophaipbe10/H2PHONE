# Full-device TUN proxy

H2PHONE ships one active proxy implementation: app-to-`H2TunnelDaemon` XPC plus a jailbreak-native utun and pinned `tun2proxy` engine.

## Runtime flow

1. The Proxy screen validates and stores the endpoint and optional credentials.
2. `H2TunnelManager` connects to `com.h2phone.tunnel-daemon`.
3. The root daemon discovers the current upstream IPv4 route and installs a host bypass for the proxy server.
4. The daemon creates and configures utun, installs split-default IPv4 routes, captures IPv6 into the non-forwarding tunnel, and temporarily points the active Wi-Fi service at an IPv4 DNS resolver.
5. `tun2proxy` handles IPv4 TCP and virtual DNS through the authenticated HTTP or SOCKS5 upstream. The resolver address is intercepted by virtual DNS; DNS does not fall back to the physical interface.
6. Before reporting connected, the daemon resolves a random hostname and requires an IPv4 answer from the virtual `198.18.0.0/15` pool.
7. IPv6 and unsupported UDP/QUIC fail closed instead of using the physical IP.

If DNS readiness times out, the daemon stops the engine and restores routes and the original DNS configuration. An unexpected engine exit keeps the fail-closed routes installed. An explicit disconnect removes the routes and restores the original Wi-Fi DNS configuration. A daemon restart also restores a saved DNS configuration before accepting new sessions.

## Packaging

- Rootless daemon: `/var/jb/usr/libexec/H2TunnelDaemon`, system launchd domain.
- RootHide daemon: `/basebin/H2TunnelDaemon`, user/501 launchd domain with setuid root.
- `network-cmds` supplies `route` and `ifconfig` until these operations are replaced with native routing sockets and ioctls.
- The installer detects RootHide from the installed TunnelDaemon path and starts the launchd job in the background so Sileo does not wait for daemon bootstrap.

The former SystemConfiguration Wi-Fi proxy helper and CLI fallback live only in the separate historical H2Phone-IOS repository and are not part of this source tree or package.

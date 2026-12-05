# Tun2Proxy dependency

H2PHONE uses the MIT-licensed `tun2proxy` engine for the userspace TCP/IP stack and authenticated HTTP/SOCKS proxy transport.

- Upstream: https://github.com/tun2proxy/tun2proxy
- Pinned commit: `71ca63da61426ac5cda782ae5465fb7c146db0e4`
- The release workflow builds `libtun2proxy.a` for `aarch64-apple-ios`.
- Generated binaries are not committed. The expected build path is `lib/libtun2proxy.a`.

Do not replace this engine with raw packet-to-socket forwarding: that does not implement TCP sequence, acknowledgement, retransmission, flow control, or checksums.

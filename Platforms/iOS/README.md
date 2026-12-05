# iOS platform

The iOS platform has two separate execution environments:

- `Core/`: host-side .NET contracts, discovery, transport, and commands used by `Server`.
- `Device/`: native Objective-C/Swift/Logos code installed on a jailbroken iPhone.

The host communicates with the device Agent through the supported transport. Privileged device operations are delegated to narrowly scoped helpers instead of exposing a privileged network daemon.

See [Device/README.md](Device/README.md) for the native package and [Device/docs/README.md](Device/docs/README.md) for detailed iOS documentation.


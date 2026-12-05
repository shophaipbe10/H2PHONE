# H2PHONE

H2PHONE is a multi-platform device-management monorepo. It contains the desktop host, HTTP/realtime server, web interface, Android control core, iOS control core, and the jailbreak-side iOS application.

## Repository map

```text
H2PHONE/
├── Desktop/                  Windows desktop host and local process launcher
├── Server/                   ASP.NET Core API, SignalR hubs, and orchestration
├── Web/                      React web interface
├── Platforms/
│   ├── Android/
│   │   └── Core/             Android domain and device-control implementation
│   └── iOS/
│       ├── Core/             Host-side iOS contracts and transport logic
│       └── Device/           Native jailbreak-side iOS package
├── docs/                     Cross-platform architecture and historical decisions
├── .github/workflows/        CI and release workflows
└── H2.slnx                  .NET solution
```

## Runtime architecture

```text
Web ───────────────┐
                   ▼
Desktop ───────► Server
                   ├──► Android Core ──► ADB / Appium / scrcpy ──► Android devices
                   └──► iOS Core ──────► USB/usbmuxd or Wi-Fi ──► iOS Agent
                                                                  └──► privileged XPC helper
```

- `Web` is the operator interface and calls `Server`.
- `Desktop` starts and supervises the local Server/Web processes.
- `Server` owns APIs, realtime state, orchestration, and platform selection.
- Platform Core projects keep Android- and iOS-specific host logic separate.
- `Platforms/iOS/Device` runs on the jailbroken device. It is not a .NET Core project.

Android and iOS intentionally do not share a platform Core assembly. They may share wire contracts through the Server when a stable cross-platform contract is actually required.

## Naming conventions

- Product name: `H2PHONE`.
- .NET assemblies and namespaces: `H2.*`.
- Platform projects: `H2.Android.Core` and `H2.iOS.Core`.
- Physical folders use short responsibility names such as `Core`, `Device`, `App`, `UI`, and `ProxyHelper`.
- iOS source filenames and internal symbols use responsibility names without a redundant product prefix.
- Compatibility identifiers remain `com.h2phone.*` so package upgrades, preferences, XPC services, and existing installations continue to work.
- The existing database filename remains `H2PHONEDB.db` to preserve user data compatibility.

## iOS device package

```text
Platforms/iOS/Device/
├── App/                       Native H2PHONE application and bridges
├── UI/                        SwiftUI screens, state, models, and services
├── Agent/                     Device communication agent
├── ProxyHelper/               Privileged Wi-Fi proxy helper
├── Tweak/                     Injected hooks
├── layout/                    Debian package and launchd filesystem layout
├── Scripts/                   Source/build verification scripts
├── Tests/                     Host-runnable source tests
└── docs/                      iOS-device-specific documentation
```

The installed iOS application, executable, and Home Screen label are `H2PHONE`. The generated Objective-C bridge is therefore named `H2PHONE-Swift.h`. This generated name is separate from source filename conventions.

## Documentation policy

Documentation is placed according to ownership:

- Root `README.md`: repository map, boundaries, naming, and primary commands.
- Root `docs/`: cross-platform architecture, decisions, and historical plans/specifications.
- Component `README.md`: a component's purpose, public boundary, and entry points.
- Component `docs/`: detailed documentation that applies only to that component.
- Source comments: local invariants that must stay beside the implementation.

Do not create a `docs` directory for every source folder. Small implementation folders such as `Models`, `Services`, and `Components` should be understandable from naming and code structure. Add local documentation only when a component has its own build, deployment, protocol, security boundary, or operational workflow.

See [docs/README.md](docs/README.md) for the documentation index.

See [BUILD.md](BUILD.md) for complete build commands and output locations for every component.

## Build and test

### .NET

```powershell
dotnet restore .\H2.slnx
dotnet build .\H2.slnx -c Release --no-restore
```

### Web

```powershell
cd .\Web
npm install
npm run build
```

### iOS device source checks

```powershell
.\Platforms\iOS\Device\Scripts\verify-structure.ps1
.\Platforms\iOS\Device\Tests\SourceTests.ps1
.\Platforms\iOS\Device\Tests\DeviceCatalogTests.ps1
node .\Platforms\iOS\Device\Tests\WebFingerprintScriptTests.mjs
```

The jailbreak package itself is built with Theos through the iOS release workflow. See [Platforms/iOS/Device/docs/build-install.md](Platforms/iOS/Device/docs/build-install.md).

## Compatibility rules

Before renaming or relocating persistent/runtime identities, review all consumers. In particular, do not casually change:

- `com.h2phone.*` bundle, package, notification, preference, and Mach service identifiers.
- `H2PHONEDB.db`.
- launchd labels and XPC service names.
- persisted preference paths and backup locations.

Folder, project, and source-symbol names can be refactored independently when their build references and tests are updated.


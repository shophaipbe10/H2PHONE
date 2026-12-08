# H2PHONE build guide

This document lists the supported commands for building each part of the H2PHONE monorepo.

## Requirements

### Windows host projects

- Windows 10/11.
- .NET 8 SDK.
- Node.js and npm for the Web project.
- PowerShell 7 is recommended.

Verify the tools:

```powershell
dotnet --version
node --version
npm --version
```

### iOS device package

- macOS runner or another environment supported by Theos.
- Theos and an iOS SDK.
- RootHide Theos when building the RootHide package.

The native iOS package cannot be built directly with the Windows .NET build. Tagged releases are normally built by GitHub Actions.

## Restore dependencies

Run these commands after cloning or when dependencies change:

```powershell
cd D:\HAIDEV\H2PHONE

dotnet restore .\H2.slnx

cd .\Web
npm ci
cd ..
```

Use `npm install` instead of `npm ci` only when intentionally updating JavaScript dependencies or the lockfile.

## Build all Windows components

```powershell
cd D:\HAIDEV\H2PHONE

dotnet restore .\H2.slnx
dotnet build .\H2.slnx -c Release --no-restore

cd .\Web
npm ci
npm run build
cd ..
```

`H2.slnx` builds Desktop, Server, and Android Core. Web is built separately because it uses Node.js.

## Desktop

Build:

```powershell
cd D:\HAIDEV\H2PHONE
dotnet build .\Desktop\H2.Desktop.csproj -c Release
```

Run the built application:

```powershell
.\Desktop\bin\Release\net8.0-windows\H2.Desktop.exe
```

Output directory:

```text
Desktop/bin/Release/net8.0-windows/
```

## Server

Build:

```powershell
cd D:\HAIDEV\H2PHONE
dotnet build .\Server\H2.Server.csproj -c Release
```

Run from source:

```powershell
dotnet run --project .\Server\H2.Server.csproj -c Release
```

Output directory:

```text
Server/bin/Release/net8.0/
```

The build copies `Server/Resources/Wallpapers/anhnen.jpg` into:

```text
Server/bin/Release/net8.0/Resources/Wallpapers/anhnen.jpg
```

To change the default Android wallpaper, replace `Server/Resources/Wallpapers/anhnen.jpg` while keeping the same filename, then rebuild Server.

## Web

Install dependencies and build:

```powershell
cd D:\HAIDEV\H2PHONE\Web
npm ci
npm run build
```

Development server:

```powershell
npm run dev
```

Output directory:

```text
Web/dist/
```

Warnings about SignalR pure annotations or large JavaScript chunks are currently non-fatal when the build finishes with `built`.

## Server and Android backend

Build:

```powershell
cd D:\HAIDEV\H2PHONE
dotnet build .\Server\H2.Server.csproj -c Release
```

Output directory:

```text
Server/bin/Release/net8.0/
```

The Android backend is compiled directly into `H2.Server`; it is no longer a separate project.

## iOS device source checks

These checks run on Windows without compiling the Theos package:

```powershell
cd D:\HAIDEV\H2PHONE

.\DeviceApps\iOS\H2PHONE\Scripts\verify-structure.ps1
.\DeviceApps\iOS\H2PHONE\Tests\SourceTests.ps1
.\DeviceApps\iOS\H2PHONE\Tests\DeviceCatalogTests.ps1
node .\DeviceApps\iOS\H2PHONE\Tests\WebFingerprintScriptTests.mjs
```

Expected results include:

- Structure check passes.
- Source assertions pass.
- Device catalog checks pass.
- Web fingerprint script checks pass.

## iOS rootless package

Run in a Theos-compatible environment:

```bash
cd DeviceApps/iOS/H2PHONE
make clean
make package THEOS_PACKAGE_SCHEME=rootless
```

The package is written under:

```text
DeviceApps/iOS/H2PHONE/packages/
```

## iOS RootHide package

Use RootHide Theos:

```bash
cd DeviceApps/iOS/H2PHONE
make clean
make package THEOS_PACKAGE_SCHEME=roothide
```

Do not install the ordinary rootless package on RootHide or the RootHide package on an ordinary rootless jailbreak.

## GitHub Actions iOS release

The iOS release workflow runs for a new `v*` tag. Example:

```powershell
git tag -a v0.4.0 -m "H2PHONE iOS v0.4.0"
git push origin v0.4.0
```

Never reuse, move, or overwrite an existing release tag. Create the next unused version instead.

The workflow produces separate assets:

```text
com.h2phone.ios-rootless.deb
com.h2phone.ios-roothide.deb
```

## Clean rebuild

Use a clean rebuild when generated outputs may be stale:

```powershell
cd D:\HAIDEV\H2PHONE

dotnet clean .\H2.slnx -c Release
dotnet restore .\H2.slnx
dotnet build .\H2.slnx -c Release --no-restore

cd .\Web
npm run build
cd ..
```

For iOS/Theos:

```bash
cd DeviceApps/iOS/H2PHONE
make clean
make package THEOS_PACKAGE_SCHEME=rootless
```

## Database note

The operational database is intentionally visible to Git at:

```text
Server/bin/Debug/net8.0/Database/H2PHONEDB.db
```

Building Release does not replace this Debug database. Close or pause Server before copying or manually committing the database so Git does not capture it during an active write transaction.


# Build and install

## Build with GitHub Actions

Release packages are built on the macOS runner defined in the monorepo workflow `../../../.github/workflows/ios-release.yml`. No Ubuntu, WSL or local Theos installation is required on the Windows computer.

The workflow runs only when a version tag matching `v*` is pushed. A normal `git push origin develop` does not trigger it. The runner installs the official Theos toolchain for the standard rootless build and RootHide's Theos fork for the RootHide build, then attaches both packages to the matching GitHub Release.

1. Update the package version in `control`.
2. Commit and push source changes to `develop`.
3. Create and push a new matching tag, for example `v0.1.31`. Never reuse an existing release tag.
4. Open GitHub Actions and wait for **Build rootless and RootHide release** to complete.
5. Download the package matching the active jailbreak:
   - `com.h2phone.ios-rootless.deb` for standard Dopamine rootless.
   - `com.h2phone.ios-roothide.deb` for RootHide.
6. Ex
   - git commit and git push
   - git tag v0.1.35 and git push origin v0.1.35 (git action)
     The workflow isolates the two build outputs before copying both stable filenames into `packages/`, so one scheme cannot overwrite the other.

## Install on the iPhone

Transfer the matching `.deb` to the jailbroken iPhone and install it with Sileo or another compatible package manager. RootHide users must install the `-roothide.deb` asset; Sileo will reject the standard rootless asset in a RootHide environment. Restart the selected target app after changing its profile. For Safari, fully close and reopen Safari so newly created web views receive the document-start script.

Device behavior must be verified on the target iPhone. A successful CI build proves compilation and packaging only; it does not prove that every private API or fingerprint path behaves identically on every iOS/jailbreak combination.

## Device control transports

The package installs `H2Agent` as a separate launchd job running as `mobile`. H2PHONE displays the six-digit pairing code on its Dashboard.

- USB: install the Apple Devices/iTunes USB driver and `libimobiledevice` on Windows so `idevice_id` and `iproxy` are available in `PATH`. The Server discovers the UDID and forwards a random local port to device port `29482`.
- Wi-Fi: connect the computer and iPhone to the same LAN, enter the iPhone's private IP address, port `29482`, and the pairing code.

Both transports use the same token-authenticated JSON-RPC protocol. The Wi-Fi MVP is intended only for a trusted LAN and is not an Internet-facing service. Root operations remain behind `ProxyHelper` XPC.

## Lightweight login backup test

New snapshots use the v0.1.76-style login scope: main and App Group containers, including hidden files and `Library/Preferences`, excluding `Library/Caches`, `tmp` and iOS container-manager metadata. Files are copied with Foundation and regular-file sizes are checked. This is not a full-device or system Keychain backup. Existing Keychain profile isolation, fixed original-profile identity, activation-before-restore and empty-snapshot protection remain unchanged. Older extension snapshots remain readable; new snapshots do not include extension containers.

On-device validation reported by the user for v0.1.101 on 2026-12-01: after changing profiles, TikTok remained logged in and did not ask for topic selection again. This confirms the reported flow on that device and app only; Facebook and other apps have not been validated. For additional apps, log in, change profiles, restore, relaunch, and verify their behavior separately. Server-side state is outside the snapshot scope.

Relative paths still resolve container/parent aliases without following symbolic-link leaves. Entries outside the resolved container fail explicitly. Existing snapshots and profiles are not deleted by this update.

Full metadata/inventory verification, explicit protection-class manipulation and preferences-daemon restarts have been removed. Phone adds no encryption layer; iOS Data Protection still applies. Top-level container directories remain in place during cleanup. Disposable caches beneath Library are cleared during cleanup but are not captured or restored.

Version 0.1.96 adds content-only verification without expanding the lightweight backup scope. New manifests contain relative-path inventories with streaming SHA-256 and sizes for every included regular file (including MMKV, CRC and Preferences files), directory entries and symbolic-link targets in main and App Group containers. Copies are compared with a pre-copy source inventory before cleanup. Saved payloads are checked against their manifests before restore, and restored containers are compared against the payload before success. Only intentionally retained top-level directories may be extra; their unexpected descendants still fail verification. Metadata and excluded cache content are not verified. Old snapshots remain readable, with a warning that their original contents cannot be authenticated; their restored contents are checked against the current payload. Hashing adds I/O and may make large backups slower.

Logs record verified snapshot/restore slot IDs, bundle IDs, App Group counts, and the first differing relative path on failure. Manifest serialization/write failures include the destination path and error domain/code, plus any underlying filesystem error. Activation logs include the generated device UUID and Keychain namespace, or the fixed Original slot and unscoped Keychain state; no tokens or file contents are logged. These are configuration diagnostics, not proof that every app consumed restored state. Content equality does not prove preferences-daemon cache consistency or server-side onboarding state.

Follow-up diagnostics record the actual departing/target profile IDs, staging IDs and successful staging-to-slot promotions. Original activation no longer prints a hard-coded slot: existing saved Original profiles may retain legacy UUIDs, which this update does not migrate or delete. Missing target snapshots are logged explicitly. New snapshot and restore logs list included regular files matching MMKV names, `.crc` suffixes and `Library/Preferences/`, with relative paths, sizes and SHA-256 plus per-container match counts. This filter is diagnostic only, not proof of where TikTok stores onboarding. File names and hashes may be sensitive; redact private paths before sharing logs. Existing snapshots without inventories cannot provide these historical file listings.

Preferences diagnostics additionally inspect `Library` and `Library/Preferences` in each copied container before copying and after successful verification. Phases distinguish `backup/live`, `backup/payload`, `restore/payload` and `restore/live`. Logs distinguish missing paths, filesystem errors, directory entry counts and symbolic links (reported without traversing them), list immediate Preferences entries and excluded immediate Library entries, and never read preference values. Diagnostic failures are logged without changing backup behavior. For a clean reproduction, save the previous debug log, remove only that log, then run one Original → new profile → Original cycle and collect the complete new log after reopening TikTok. The reported TikTok result is limited to the tested device and release.

Copy loops drain temporary objects per entry and retain failures outside those pools. Process-termination errors retain their existing lifetime protection across pool drainage. Quiescence observation skips disposable caches and tmp, avoiding repeated traversal of growing video caches after browsing. Without a new crash report these changes do not establish the cause of the reported crash.

App shutdown retains SIGTERM followed by SIGKILL after a grace period. Backup milestones and failures are logged. A SIGSEGV cannot be converted into a normal error by an Objective-C exception handler; collect the new H2 `.ips` report if the repeated-cycle test still crashes.

Selected backup apps can remain open when Change starts. Extension shutdown first requests RunningBoard termination. If that API rejects the request, Phone rechecks the PID's executable against the installed extension directory before sending SIGTERM; extensions still running after the grace period receive a similarly verified SIGKILL. Copying still waits for the main app and all observed bundle processes to exit and for container quiescence. Failure to verify or stop a process aborts backup instead of copying live data. Test Change with TikTok open and with a background extension active on the target iPhone; a local source check cannot validate private API behavior.

# Source layout

Last updated: 2026-12-05

The v0.3 source tree is organized by runtime responsibility.

## `App/`

Native application entry point and Objective-C services:

- `H2AppDelegate.*`: application lifecycle and SwiftUI root installation.
- `H2ConfigManager.*`: persisted profile configuration and runtime notifications.
- `H2InstalledAppService.*`: installed-app discovery for the SwiftUI app list.
- `H2ProfileActivationService.*`: Swift bridge for profile activation and restoration.
- `AppDataBackup*`: transactional app-data backup, cleanup, restore, and policy.
- `H2AppContainerResolver.*`: main/App Group container discovery.
- `H2AppProcessController.*`: process termination and quiescence checks.
- `H2ProxyConfigService.*`: persisted proxy form configuration.
- `H2SystemWiFiProxyClient.*`: XPC client and retained internal CLI fallback.
- `H2Logger.h/.m`: shared native technical logger for System, Profile, Backup, and Proxy events. The header exposes categories/levels to Objective-C and Swift; the implementation formats entries and persists them through `H2ConfigManager`.
- `H2ProxyHelperProtocol.h`: shared XPC protocol.

The obsolete UIKit settings and app-list controllers were removed in v0.3 because `H2RootViewControllerFactory` installs the SwiftUI interface directly.

## `UI/`

- `App/`: SwiftUI/non-Theos entry point and UIKit root factory.
- `Core/`: shared store, design system, display formatting, and user-facing error conversion.
  - `H2Message.swift`: converts Swift/Objective-C errors into short messages safe to display in SwiftUI. It does not write diagnostic logs.
- `Components/`: reusable SwiftUI building blocks such as cards, status badges, device glyphs, and the H2 brand icon.
- `Features/`: screen-level views.
  - `RootView.swift`: root tabs, shared operation presentation, and rollback confirmation.
  - `DashboardView.swift`: active profile summary, Change action, and recent profiles.
  - `ProfilesView.swift`: searchable profile history, rollback selection, and deletion.
  - `TargetAppViews.swift`: installed-app list and per-app toggles.
  - `ProfileSettingsView.swift`: profile-generation settings.
  - `ProxyView.swift`: system Wi-Fi proxy UI.
- `Models/`: application data types and generated-profile models.
  - `DeviceProfile.swift`: profile and per-app backup summary.
  - `TargetApp.swift`: installed target-app state.
  - `OperationState.swift`: long-running operation UI state.
  - Shared display formatting lives in `Core/DisplayFormatters.swift`, outside the model layer.
- `Services/`: Swift orchestration and persistence services.
  - `Device/`: device-service contract, installed-app bridge, operation support, errors, and preview fallback.
  - `Profile/`: profile generation, settings, history, Change, Restore, and the shared backup transaction.
- `Preview/`: DEBUG-only SwiftUI fixtures; never runtime defaults.

## `Tweak/`

Injected hooks and selected-app runtime behavior. `Tweak.xm` is the main hook entry point; focused helpers own WebKit fingerprint, Keychain namespace, and legacy proxy-hook logic.

## `ProxyHelper/`

Privileged XPC daemon for SystemConfiguration Wi-Fi proxy changes. `SystemConfigurationShim.h` resolves the required SystemConfiguration symbols across ordinary rootless and RootHide environments.

## `layout/`

Package installation scripts and static launchd property lists. RootHide and ordinary rootless intentionally use different proxy-helper plist files.

## `Tests/` and `Scripts/`

Source-policy tests, generator/catalog tests, and repository structure checks.

## Naming rules

- Name Objective-C runtime types and exported symbols after their responsibility without a redundant product prefix. Keep `H2PHONE` only where the build target/product identity requires it.
- Name Swift files after the primary models, screens, or services they contain.
- Use `Legacy` only for compatibility code that is still executed or required for migration.
- Historical bundle IDs may remain as explicitly named legacy constants, but must not be presented as active products.
- Keep historical file names inside dated design documents unchanged; those documents describe the repository at the time they were written.

## Logging and user messages

Keep technical diagnostics separate from text displayed to the user:

- Call `H2Logger` for technical events, including successful operations, warnings, and failures. Supply an `LogType` and `LogLevel`. The native Objective-C implementation is intentional because Profile, Backup, and Proxy XPC/CLI are native Objective-C callers. Swift can access it through `Bridging-Header.h`; do not add a duplicate `H2Logger.swift`.
- Call `H2Message.from(error)` only when an `Error` must become a user-facing SwiftUI message. It prefers typed localized errors and safely falls back to `NSError`. It is not a logger and must not be used as the diagnostic store.
- `H2SystemWiFiProxyClient` keeps its per-request XPC/CLI log buffer so the existing proxy diagnostics behavior remains available. Each line also passes through `H2Logger` for the shared persistent log.
- UI success/error presentation remains owned by feature/store state. Adding a diagnostic entry must not automatically expose internal logs in the UI.

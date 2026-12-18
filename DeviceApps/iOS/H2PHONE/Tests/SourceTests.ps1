$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$fingerprint = Get-Content -Raw (Join-Path $repoRoot 'Tweak/WebFingerprint.m')
$tweak = Get-Content -Raw (Join-Path $repoRoot 'Tweak/Tweak.xm')
$config = Get-Content -Raw (Join-Path $repoRoot 'App/H2ConfigManager.m')
$rootMakefile = Get-Content -Raw (Join-Path $repoRoot 'Makefile')
$phoneEntitlements = Get-Content -Raw (Join-Path $repoRoot 'App/App.entitlements')
$phoneRootHideEntitlementsPath = Join-Path $repoRoot 'App/App.roothide.entitlements'
$phoneRootHideEntitlements = if (Test-Path $phoneRootHideEntitlementsPath) { Get-Content -Raw $phoneRootHideEntitlementsPath } else { '' }
$phoneMakefile = Get-Content -Raw (Join-Path $repoRoot 'App/Makefile')
$phoneInfoPlist = Get-Content -Raw (Join-Path $repoRoot 'App/Resources/Info.plist')
$phoneAppDelegate = Get-Content -Raw (Join-Path $repoRoot 'App/H2AppDelegate.m')
$swiftFactoryPath = Join-Path $repoRoot 'UI/App/H2RootViewControllerFactory.swift'
$swiftFactory = if (Test-Path $swiftFactoryPath) { Get-Content -Raw $swiftFactoryPath } else { '' }
$dashboardViews = @(
    'UI/Features/DashboardView.swift'
    'UI/Features/ProfilesView.swift'
    'UI/Features/RootView.swift'
    'UI/Components/H2BrandIcon.swift'
) | ForEach-Object { Get-Content -Raw (Join-Path $repoRoot $_) } | Out-String
$targetAppViews = Get-Content -Raw (Join-Path $repoRoot 'UI/Features/TargetAppViews.swift')
$swiftStore = Get-Content -Raw (Join-Path $repoRoot 'UI/Core/H2Store.swift')
$deviceProfileModel = Get-Content -Raw (Join-Path $repoRoot 'UI/Models/DeviceProfile.swift')
$targetAppModel = Get-Content -Raw (Join-Path $repoRoot 'UI/Models/TargetApp.swift')
$h2Message = Get-Content -Raw (Join-Path $repoRoot 'UI/Core/H2Message.swift')
$swiftDeviceService = @(
    'UI/Services/Device/DeviceService.swift'
    'UI/Services/Device/DeviceErrors.swift'
    'UI/Services/Device/OperationSupport.swift'
    'UI/Services/Device/InstalledAppService.swift'
    'UI/Services/Device/UnavailableService.swift'
    'UI/Services/Profile/ProfileBackupTransaction.swift'
    'UI/Services/Profile/ProfileChangeService.swift'
    'UI/Services/Profile/ProfileRestoreService.swift'
) | ForEach-Object { Get-Content -Raw (Join-Path $repoRoot $_) } | Out-String
$deviceProfileGenerationService = Get-Content -Raw (Join-Path $repoRoot 'UI/Services/Profile/ProfileGenerationService.swift')
$generatedDeviceProfile = Get-Content -Raw (Join-Path $repoRoot 'UI/Models/GeneratedDeviceProfile.swift')
$profileSettingsModelPath = Join-Path $repoRoot 'UI/Models/ProfileGenerationSettings.swift'
$profileSettingsModel = if (Test-Path $profileSettingsModelPath) { Get-Content -Raw $profileSettingsModelPath } else { '' }
$profileSettingsServicePath = Join-Path $repoRoot 'UI/Services/Profile/ProfileSettingsService.swift'
$profileSettingsService = if (Test-Path $profileSettingsServicePath) { Get-Content -Raw $profileSettingsServicePath } else { '' }
$profileHistoryServicePath = Join-Path $repoRoot 'UI/Services/Profile/ProfileHistoryService.swift'
$profileHistoryService = if (Test-Path $profileHistoryServicePath) { Get-Content -Raw $profileHistoryServicePath } else { '' }
$targetAppPreferencesServicePath = Join-Path $repoRoot 'UI/Services/TargetApp/PreferencesService.swift'
$targetAppPreferencesService = if (Test-Path $targetAppPreferencesServicePath) { Get-Content -Raw $targetAppPreferencesServicePath } else { '' }
$profileSettingsViewPath = Join-Path $repoRoot 'UI/Features/ProfileSettingsView.swift'
$profileSettingsView = if (Test-Path $profileSettingsViewPath) { Get-Content -Raw $profileSettingsViewPath } else { '' }
$installedAppServicePath = Join-Path $repoRoot 'App/H2InstalledAppService.m'
$installedAppService = if (Test-Path $installedAppServicePath) { Get-Content -Raw $installedAppServicePath } else { '' }
$backupTypesHeaderPath = Join-Path $repoRoot 'App/H2AppDataBackupTypes.h'
$backupTypesHeader = if (Test-Path $backupTypesHeaderPath) { Get-Content -Raw $backupTypesHeaderPath } else { '' }
$backupTypesPath = Join-Path $repoRoot 'App/H2AppDataBackupTypes.m'
$backupTypes = if (Test-Path $backupTypesPath) { Get-Content -Raw $backupTypesPath } else { '' }
$containerResolverPath = Join-Path $repoRoot 'App/H2AppContainerResolver.m'
$containerResolver = if (Test-Path $containerResolverPath) { Get-Content -Raw $containerResolverPath } else { '' }
$processControllerPath = Join-Path $repoRoot 'App/H2AppProcessController.m'
$processController = if (Test-Path $processControllerPath) { Get-Content -Raw $processControllerPath } else { '' }
$backupServicePath = Join-Path $repoRoot 'App/H2AppDataBackupService.m'
$backupService = if (Test-Path $backupServicePath) { Get-Content -Raw $backupServicePath } else { '' }
$activationServicePath = Join-Path $repoRoot 'App/H2ProfileActivationService.m'
$activationService = if (Test-Path $activationServicePath) { Get-Content -Raw $activationServicePath } else { '' }
$bridgingHeaderPath = Join-Path $repoRoot 'App/Bridging-Header.h'
$bridgingHeader = if (Test-Path $bridgingHeaderPath) { Get-Content -Raw $bridgingHeaderPath } else { '' }
$monorepoRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot '../../..'))
$releaseWorkflow = Get-Content -Raw (Join-Path $monorepoRoot '.github/workflows/ios-release.yml')
$buildDocs = Get-Content -Raw (Join-Path $repoRoot 'docs/build-install.md')
$proxyView = Get-Content -Raw (Join-Path $repoRoot 'UI/Features/ProxyView.swift')
$postinst = Get-Content -Raw (Join-Path $repoRoot 'layout/DEBIAN/postinst')
$tunnelDaemon = Get-Content -Raw (Join-Path $repoRoot 'TunnelDaemon/main.m')
$tunnelMakefile = Get-Content -Raw (Join-Path $repoRoot 'TunnelDaemon/Makefile')
$kernelControlShim = Get-Content -Raw (Join-Path $repoRoot 'TunnelDaemon/KernelControlShim.h')
$tunnelManager = Get-Content -Raw (Join-Path $repoRoot 'App/H2TunnelManager.m')

if ($processController -match 'Class\s*<\s*RunningBoardRuntime\s*>\s*requestClass') {
    throw 'The dynamic RBSTerminateRequest class must remain an unqualified Class so Clang exposes NSObject class methods.'
}
if ($backupService -match 'errorHandler:\s*\^BOOL[^\{]*\{[^\}]*\*error\s*=') {
    throw 'ARC blocks must not capture an autoreleasing NSError double-pointer out-parameter.'
}

function Assert-SourceContains {
    param([string]$Source, [string]$Pattern, [string]$H2Message)
    if ($Source -notmatch $Pattern) { throw $H2Message }
}

Assert-SourceContains $phoneMakefile '(?m)^APPLICATION_NAME\s*=\s*H2PHONE\s*$' `
    'The application executable name must remain H2PHONE.'
Assert-SourceContains $phoneInfoPlist '<key>CFBundleExecutable</key><string>H2PHONE</string>' `
    'CFBundleExecutable must match the H2PHONE executable produced by Theos.'
Assert-SourceContains $phoneInfoPlist '<key>CFBundleName</key><string>H2PHONE</string>' `
    'CFBundleName must remain H2PHONE.'
if ($rootMakefile -match '(?m)^SUBPROJECTS\s*=.*\bAgent\b') {
    throw 'Removed iOS control Agent must not be packaged.'
}
if ($dashboardViews -match 'Điều khiển máy tính|pairingCode|Mã ghép đôi') {
    throw 'The iPhone dashboard must not expose the removed pairing-code UI.'
}
if ($postinst -match 'H2Agent|com\.h2phone\.agent|29482') {
    throw 'The installer must not contain the removed device-control Agent migration.'
}
if ($proxyView -match 'H2SystemWiFiProxyClient|restoreWithErrorMessage') {
    throw 'The active TUN UI must not invoke the legacy Wi-Fi proxy client.'
}
Assert-SourceContains $proxyView '\.disabled\(tunnelConnected\s*\|\|\s*applyingTunnel\)' `
    'Connected or in-flight TUN settings must be read-only until disconnect completes.'
Assert-SourceContains $proxyView 'foregroundStyle\(isClearEnabled\s*\?\s*Color\.red\s*:\s*Color\.secondary\)' `
    'Clear must use the destructive color only while actionable and a neutral color while disabled.'
Assert-SourceContains $proxyView '(?s)\.disabled\(!isClearEnabled\).*?private\s+var\s+isClearEnabled:\s*Bool\s*\{.*?hasStoredContent\s*&&\s*!applyingTunnel\s*&&\s*!tunnelConnected' `
    'Clear enabled state must include content and exclude connected or in-flight TUN states.'

Assert-SourceContains $fingerprint 'NSJSONSerialization\s+dataWithJSONObject' `
    'Fingerprint User-Agent must be encoded with NSJSONSerialization.'
Assert-SourceContains $fingerprint 'NSJSONWritingFragmentsAllowed' `
    'Top-level User-Agent JSON encoding must allow scalar fragments.'
Assert-SourceContains $fingerprint 'WebFingerprintScript\s*\(' `
    'The fingerprint script builder must be exposed for focused tests.'

$initHook = [regex]::Match(
    $tweak,
    '(?s)-\s*\(instancetype\)initWithFrame:\(CGRect\)frame configuration:\(WKWebViewConfiguration \*\)configuration\s*\{(?<body>.*?)\n\}'
)
if (-not $initHook.Success) { throw 'WKWebView configuration initializer hook was not found.' }
$body = $initHook.Groups['body'].Value
$configureIndex = $body.IndexOf('ConfigureWebView(configuration)')
$origIndex = $body.IndexOf('%orig')
if ($configureIndex -lt 0 -or $origIndex -lt 0 -or $configureIndex -gt $origIndex) {
    throw 'Fingerprint user script must be attached to the configuration before WKWebView initialization.'
}

Assert-SourceContains $fingerprint '(?s)if\s*\(enabled\).*?NSString \*currentScript\s*=\s*WebFingerprintScript' `
    'Runtime evaluation must build the enabled script in UpdateWebFingerprint.'
Assert-SourceContains $fingerprint 'objc_getAssociatedObject\s*\(webView,\s*&FingerprintAppliedKey\)' `
    'Runtime disable must be gated by per-web-view H2 state.'
Assert-SourceContains $fingerprint 'WKUserScriptInjectionTimeAtDocumentStart' `
    'Fingerprint injection must occur at document start.'
Assert-SourceContains $fingerprint 'forMainFrameOnly:NO' `
    'Fingerprint injection must include subframes.'
Assert-SourceContains $fingerprint 'BrowserProfile\s*\(' `
    'Only a browser-safe subset of the native profile may be serialized into JavaScript.'
Assert-SourceContains $fingerprint 'n\.safari=n\.safari===true' `
    'The injected script must select Safari-safe behavior from its explicit payload.'
Assert-SourceContains $fingerprint 'if\(s\.safari\)return;' `
    'Safari must skip invasive fingerprint overrides after profile-linked browser properties are installed.'

$plist = Get-Content -Raw (Join-Path $repoRoot 'Tweak/Hook.plist')
Assert-SourceContains $plist 'com\.apple\.mobilesafari' `
    'The tweak filter must explicitly include MobileSafari.'

foreach ($key in @('memory', 'cores', 'screenWidth', 'screenHeight', 'screenScale', 'carrier', 'latitude', 'longitude', 'battery', 'build', 'darwin')) {
    Assert-SourceContains $config ('@"' + $key + '"') "Profiles must define $key."
}
Assert-SourceContains $config '(?s)@"schema":\s*@2.*?@"generatedProfile".*?NSPropertyListSerialization.*?NSDataWritingAtomic' `
    'Generated profiles must be stored atomically in schema 2.'
Assert-SourceContains $config '(?s)\[value\[@"schema"\]\s+isEqual:@1\].*?generatedProfile.*?enabledApps' `
    'Schema-1 configs must migrate their preset and enabled applications.'
Assert-SourceContains $tweak '(?s)Profile\(void\).*?config\[@"generatedProfile"\]' `
    'The tweak must consume the generated profile directly from effective config.'
Assert-SourceContains $tweak 'ProfileString\(NSDictionary<NSString \*, id> \*profile,\s*NSString \*key\)' `
    'Generated-profile string hooks must validate NSString values before returning them.'
Assert-SourceContains $tweak 'ProfileNumber\(NSDictionary<NSString \*, id> \*profile,\s*NSString \*key\)' `
    'Generated-profile numeric hooks must validate finite NSNumber values before conversion.'
Assert-SourceContains $config 'CFBooleanGetTypeID\(\)' `
    'Generated-profile numeric validation must reject boolean values.'
Assert-SourceContains $config 'Profile validation error:' `
    'Rejected profile values must produce a diagnostic in the app log.'
Assert-SourceContains $config 'logProfileValidationIssue:issue context:' `
    'Profile validation diagnostics must be deduplicated and logged at rejection points.'
Assert-SourceContains $config 'ConfigEnabled\(value\[@"enabled"\]\)' `
    'Invalid config enabled values must safely normalize to Fake OFF.'
Assert-SourceContains $fingerprint 'SafeBrowserNumber\(profile\[@"screenWidth"\],\s*@390' `
    'Malformed browser dimensions must fall back to valid numeric values.'
Assert-SourceContains $fingerprint 'n\.profile=\{screenWidth:safeNumber\(p\.screenWidth,390' `
    'The injected script must validate browser payload types before using them.'
Assert-SourceContains $activationService '(?s)activateProfile:.*?enabledApps:.*?activateGeneratedProfile' `
    'The Swift bridge must activate a generated profile and its selected applications.'
$nativeActivation = [regex]::Match($activationService, '(?s)\+\s*\(BOOL\)activateProfile:\(NSDictionary.*?enabledApps:.*?error:.*?\{(?<body>.*?)\n\}')
if (-not $nativeActivation.Success -or $nativeActivation.Groups['body'].Value -match 'setAppEnabled') {
    throw 'Generated activation must not rewrite the whole config once per selected application.'
}
Assert-SourceContains $config '(?s)activateGeneratedProfile:.*?previousApps.*?unionSet.*?publishRuntimeStateForBundleID' `
    'Profile activation must notify both newly selected and removed applications.'
Assert-SourceContains $config '(?s)publishRuntimeProfile:.*?NSPropertyListSerialization.*?notify_set_state.*?RuntimeProfileHeaderName' `
    'Generated profiles must be serialized into sandbox-safe Darwin notification state.'
Assert-SourceContains $config '(?s)runtimeProfile.*?RuntimeProfileHeaderName.*?notify_get_state.*?propertyListWithData' `
    'Injected apps must reconstruct generated profiles from Darwin notification state.'
Assert-SourceContains $config '(?s)currentHeader.*?runtimeProfileBank.*?runtimeProfileChunkName:.*?bank:' `
    'Runtime profile publication must alternate banks so readers never observe partial chunks.'
Assert-SourceContains $config '(?s)activateGeneratedProfile:.*?publishRuntimeProfile:profile.*?publishRuntimeStateForBundleID' `
    'Profile data must be published before selected applications are notified.'
$effectiveRuntimeBranch = [regex]::Match(
    $config,
    '(?s)if\s*\(token\s*>=\s*0.*?RuntimeMagic\)\s*\{(?<body>.*?)\n\s*\}'
).Groups['body'].Value
if ($effectiveRuntimeBranch -match '\[self snapshot\]') {
    throw 'The runtime-state path must not read the preferences plist from a sandboxed target app.'
}
Assert-SourceContains $config '(?s)restoreOriginal:.*?@"enabled":\s*@\(NO\).*?@"generatedProfile":\s*current\[@"generatedProfile"\].*?NSDataWritingAtomic' `
    'Restore Original must disable a generated profile without resolving it through legacy presets.'
Assert-SourceContains $tweak 'physicalMemory' 'Selected apps must receive profile physical memory.'
if ($tweak -match '%hook\s+UIScreen') {
    throw 'UIScreen must not be hooked because fake native bounds break app and Safari keyboard layout.'
}
Assert-SourceContains $fingerprint "prop\(Screen\.prototype,'width'" `
    'Browser screen width must remain isolated to JavaScript.'
Assert-SourceContains $fingerprint "prop\(window,'devicePixelRatio'" `
    'Browser DPR must remain isolated to JavaScript.'
Assert-SourceContains $tweak 'notify_register_dispatch' 'Open web views must refresh after runtime configuration changes.'
Assert-SourceContains $tweak 'bundleID isEqualToString:SafariBundleID\]\) return NO' `
    'Safari must not receive native system spoofing hooks.'
Assert-SourceContains $tweak 'WebEnabledProfile\(void\)' `
    'Safari must retain a separate profile path for its User-Agent and WebKit surface.'
if ([regex]::Matches($tweak, '%init\(WebUA\)').Count -ne 1) {
    throw 'The Safari WebKit hook group must be initialized exactly once.'
}
Assert-SourceContains $tweak '(?s)%init\(WebUA\);\s*if\s*\(\[bundleID isEqualToString:SafariBundleID\]\)\s*\{?\s*return;\s*\}?\s*dlopen\("/System/Library/Frameworks/AdSupport' `
    'Safari must initialize only the WebKit hook group and skip native hook initialization.'
Assert-SourceContains $tweak 'kern\.osrelease' 'Selected processes must receive the profile Darwin release.'
Assert-SourceContains $tweak 'SystemVersion\.plist' 'Selected processes must receive a fake SystemVersion dictionary.'
Assert-SourceContains $tweak '%hook\s+UIWebView' 'Legacy UIWebView User-Agent reads must be covered.'
Assert-SourceContains $tweak '%hook\s+NSUserDefaults' 'Cached User-Agent reads must be covered.'
Assert-SourceContains $tweak '%hook\s+NSMutableURLRequest' 'Outgoing User-Agent headers must be covered.'
Assert-SourceContains $rootMakefile 'ARCHS = arm64 arm64e' 'Safari support requires an arm64e tweak slice.'
foreach ($entitlements in @($phoneRootHideEntitlements)) {
    Assert-SourceContains $entitlements '<key>platform-application</key>\s*<true\s*/>' `
        'RootHide apps require the platform-application entitlement.'
    Assert-SourceContains $entitlements '<key>com\.apple\.private\.security\.no-sandbox</key>\s*<true\s*/>' `
        'RootHide apps require the no-sandbox entitlement.'
    Assert-SourceContains $entitlements '<key>com\.apple\.private\.security\.storage\.AppBundles</key>\s*<true\s*/>' `
        'RootHide apps require AppBundles storage access.'
    Assert-SourceContains $entitlements '<key>com\.apple\.private\.security\.storage\.AppDataContainers</key>\s*<true\s*/>' `
        'RootHide apps require AppDataContainers storage access.'
}
if ($phoneEntitlements -match 'no-sandbox|storage\.AppBundles|storage\.AppDataContainers') {
    throw 'The standard rootless H2 entitlement file must not gain RootHide-only privileges.'
}
Assert-SourceContains $phoneMakefile '(?s)ifeq\s*\(\$\(THEOS_PACKAGE_SCHEME\),roothide\).*?H2PHONE_CODESIGN_FLAGS\s*=\s*-S\$\(THEOS_PROJECT_DIR\)/App/App\.roothide\.entitlements.*?else.*?H2PHONE_CODESIGN_FLAGS\s*=\s*-S\$\(THEOS_PROJECT_DIR\)/App/App\.entitlements.*?endif' `
    'H2 must select RootHide entitlements only for the roothide scheme.'
Assert-SourceContains $phoneMakefile '(?s)H2PHONE_SWIFT_FILES\s*=.*?UI' `
    'The Theos application must compile the UI sources.'
Assert-SourceContains $phoneAppDelegate '#import\s+<H2PHONE-Swift\.h>' `
    'The Objective-C app delegate must import the generated H2 Swift header.'
Assert-SourceContains $phoneAppDelegate 'H2RootViewControllerFactory\s+makeRootViewController' `
    'The app delegate must install the SwiftUI root view controller.'
Assert-SourceContains $swiftFactory '(?s)let rootView\s*=\s*RootView\(\).*?UIHostingController\s*\(rootView:\s*rootView\)' `
    'The Swift factory must host RootView in a UIHostingController.'
Assert-SourceContains $swiftFactory '(?s)DeviceProfile\(.*?isOriginal:\s*true.*?H2Store\(deviceService:\s*InstalledAppDeviceService\(\),\s*profiles:\s*\[original\],\s*apps:\s*\[\]\)' `
    'The production app must start from a real original profile instead of PreviewData.'
Assert-SourceContains $swiftFactory '(?s)static\s+let\s+originalProfileSlotID\s*=\s*UUID\(uuidString:.*?DeviceProfile\(\s*id:\s*originalProfileSlotID' `
    'The original profile must use a stable ID so its backup slot survives controller history loss.'
Assert-SourceContains $dashboardViews 'struct\s+DashboardView[\s\S]*?ScrollView\s*\{' `
    'The dashboard must remain vertically scrollable.'
Assert-SourceContains $dashboardViews 'struct\s+H2BrandIcon:\s*View' `
    'The dashboard header must use the bundled cat app icon.'
Assert-SourceContains $dashboardViews '(?s)ToolbarItem\s*\(placement:\s*\.principal\).*?HStack.*?H2BrandIcon\(\).*?Text\s*\(\s*"H2PHONE"\s*\)' `
    'The cat icon and H2 title must form a centered dashboard header.'
Assert-SourceContains $dashboardViews '(?s)struct\s+ProfilesView.*?if\s+profile\.id\s*!=\s*store\.activeID.*?Button\s*\{\s*rollbackTarget\s*=\s*profile' `
    'Inactive profile cards must open rollback confirmation through their dedicated button.'
$profilesViewBody = [regex]::Match($dashboardViews, '(?s)struct\s+ProfilesView:\s*View(?<body>.*?)#if\s+DEBUG').Groups['body'].Value
if ($profilesViewBody -match 'H2Card|\.shadow\s*\(') {
    throw 'Profile history rows must avoid card shadows during navigation and scrolling.'
}
Assert-SourceContains $profilesViewBody '(?s)\.padding\(16\).*?\.background\(Color\.white.*?RoundedRectangle.*?\.overlay.*?profile\.id\s*==\s*store\.activeID' `
    'Profile history rows must use one lightweight solid surface and active-state border.'
if ($dashboardViews -match 'Profile gần đây|Chưa có profile gần đây|showProfiles') {
    throw 'The dashboard must not duplicate profile history now that Profile has a dedicated tab.'
}
Assert-SourceContains $profileSettingsModel 'struct\s+ProfileGenerationSettings:\s*Codable,\s*Equatable' `
    'Profile generation settings must be persistable and value-comparable.'
Assert-SourceContains $profileSettingsModel '(?s)static\s+let\s+v2IOSOptions.*?static\s+let\s+iosOptions.*?Set\(DeviceCatalog\.bundled\.devices.*?sorted.*?v2IOSOptions' `
    'iOS options must be unique, semantically sorted firmware versions from the bundled catalog with a v2 fallback.'
Assert-SourceContains $profileSettingsModel '(?s)catalogVersion:\s*Int\?\s*=\s*3.*?catalogVersion\s*==\s*2.*?v2IOSOptions.*?catalogVersion\s*=\s*3' `
    'Saved v2 iOS indexes must migrate by their old option strings into catalog version 3.'
Assert-SourceContains $deviceProfileGenerationService '(?s)private\s+func\s+versionComponents.*?\[Int\].*?private\s+func\s+compare\(_\s+left:\s*\[Int\],\s*_\s+right:\s*\[Int\]\)' `
    'Device profile generation must compare complete major, minor, and patch version components.'
Assert-SourceContains $profileSettingsModel '(?s)iPhone 7.*?iPhone 18 Pro Max.*?10\.0.*?18\.7.*?26\.5' `
    'Profile settings must expose the expanded iPhone and iOS catalog.'
Assert-SourceContains $profileSettingsModel '(?s)mutating\s+func\s+normalizeRanges.*?modelMinimumIndex.*?modelMaximumIndex.*?iosMinimumIndex.*?iosMaximumIndex' `
    'Profile settings must normalize inverted model and iOS ranges.'
Assert-SourceContains $profileSettingsModel '(?s)legacyModelOptions.*?legacyIOSOptions.*?migrateCatalogIfNeeded' `
    'Expanded catalogs must migrate indexes saved by the previous release.'
Assert-SourceContains $profileSettingsModel '(?s)struct\s+DeviceCompatibility.*?minimumIOS.*?maximumIOS.*?compatibleIOSOptions' `
    'The model catalog must expose compatible iOS bounds instead of allowing impossible pairs.'
Assert-SourceContains $deviceProfileGenerationService '(?s)allowedNames.*?DeviceHardwareSpec\.forMarketingName.*?device\.firmwares\.filter.*?noCompatibleProfile' `
    'Device generation must select only reviewed devices with compatible firmware.'
Assert-SourceContains $deviceProfileGenerationService '(?s)productType:\s*device\.identifier.*?board:\s*board.*?iosVersion:\s*firmware\.version.*?build:\s*firmware\.build.*?darwin:\s*firmware\.darwin' `
    'A generated profile must keep ProductType, board, iOS build, and Darwin from one coherent selection.'
Assert-SourceContains $generatedDeviceProfile '(?s)var\s+propertyList:.*?"model":\s*productType.*?"board":\s*board.*?"build":\s*build.*?"darwin":\s*darwin' `
    'Generated profiles must expose the native keys consumed by the tweak.'
Assert-SourceContains $profileSettingsModel '(?s)enum\s+ProfileRandomField.*?deviceName.*?deviceModel.*?iosVersion.*?idfv.*?idfa.*?imei.*?imei2.*?batteryLevel.*?timeZone.*?wifi.*?location.*?webGL' `
    'Profile settings must enumerate the full native and web fake capability catalog.'
Assert-SourceContains $profileSettingsModel '(?s)enum\s+ProfileCapabilityGroup.*?device.*?operatingSystem.*?identifiers.*?batteryAndSystem.*?network.*?location.*?locale.*?sensors.*?webFingerprint' `
    'Every fake capability must be organized into a visible settings group.'
Assert-SourceContains $profileSettingsView '(?s)ForEach\(ProfileCapabilityGroup\.allCases.*?DisclosureGroup.*?ProfileRandomField\.allCases.*?fixedFieldStatus.*?fixedFieldNote' `
    'The settings UI must show every capability and identify hooks that are currently fixed.'
Assert-SourceContains $profileSettingsModel '(?s)enum\s+ProfileRandomField.*?var\s+example:\s*String\s*\{' `
    'Every profile capability must expose lightweight example text for settings guidance.'
Assert-SourceContains $profileSettingsModel 'case\s+\.idfv:\s*return\s*"[0-9A-F]{8}(?:-[0-9A-F]{4}){3}-[0-9A-F]{12}"' `
    'The IDFV example must display a complete UUID.'
Assert-SourceContains $profileSettingsModel 'case\s+\.idfa:\s*return\s*"[0-9A-F]{8}(?:-[0-9A-F]{4}){3}-[0-9A-F]{12}"' `
    'The IDFA example must display a complete UUID.'
Assert-SourceContains $profileSettingsModel 'case\s+\.wifi:\s*return\s*"[^"]+\s-\s[0-9A-F]{2}(?::[0-9A-F]{2}){5}"' `
    'The Wi-Fi example must display a complete six-octet BSSID.'
if ($profileSettingsModel -match 'case\s+\.[A-Za-z0-9]+:\s*return\s*"[^"]*·[^"]*"') {
    throw 'Profile capability examples must use hyphens instead of centered-dot separators.'
}
if ($profileSettingsModel -match 'case\s+\.[A-Za-z0-9]+:\s*return\s*"[^"]*(?:…|\.\.\.)[^"]*"') {
    throw 'Profile capability examples must contain complete values without ellipsis placeholders.'
}
Assert-SourceContains $profileSettingsModel 'case\s+\.canvas:\s*return\s*"Dữ liệu Canvas WebKit gốc"' `
    'The Canvas example must describe the current native WebKit behavior.'
Assert-SourceContains $profileSettingsModel 'case\s+\.audio:\s*return\s*"Dữ liệu Audio WebKit gốc"' `
    'The Audio example must describe the current native WebKit behavior.'
Assert-SourceContains $profileSettingsView '(?s)capabilityRow.*?store\.generationSettings\.isEnabled\(field\).*?Text\("Ví dụ:\s*\\\(field\.example\)"\)' `
    'Every configurable profile capability must show its example value regardless of switch state.'
$capabilityRowBody = [regex]::Match($profileSettingsView, '(?s)capabilityRow\(_\s+field:\s*ProfileRandomField\)(?<body>.*?)private\s+func\s+fieldBinding').Groups['body'].Value
if ($capabilityRowBody -match 'if\s+store\.generationSettings\.isEnabled\(field\)') {
    throw 'Profile examples must remain visible when their randomization switch is off.'
}
Assert-SourceContains $profileSettingsView '(?s)else\s*\{.*?Text\(fixedFieldStatus\(field\)\).*?Text\("Ví dụ:\s*\\\(field\.example\)"\).*?Text\(fixedFieldNote\(field\)\)' `
    'Fixed profile capabilities must also show their example values.'
Assert-SourceContains $profileSettingsView '(?s)Text\("Ví dụ:\s*\\\(field\.example\)"\).*?\.fixedSize\(horizontal:\s*false,\s*vertical:\s*true\)' `
    'Long capability examples must wrap vertically instead of being clipped.'
if ($profileSettingsView -match 'Text\("Ví dụ:\s*\\\(field\.example\)"\)[\s\S]{0,160}\.lineLimit') {
    throw 'Capability examples must not be truncated with a line limit.'
}
Assert-SourceContains $profileSettingsView '(?s)Toggle\("",\s*isOn:\s*fieldBinding\(field\)\).*?\.fixedSize\(horizontal:\s*true,\s*vertical:\s*false\).*?\.padding\(\.trailing,\s*2\)' `
    'Profile setting switches must preserve their full width and stay inset from the right edge.'
Assert-SourceContains $profileSettingsService '(?s)protocol\s+ProfileSettingsService.*?load\(\).*?save\(_\s+settings:\s*ProfileGenerationSettings\).*?UserDefaults' `
    'Profile settings must use an injectable UserDefaults persistence service.'
Assert-SourceContains $swiftStore '(?s)@Published\s+var\s+generationSettings:\s*ProfileGenerationSettings.*?func\s+updateGenerationSettings.*?settingsService\.save' `
    'H2Store must publish and automatically persist generation settings.'
Assert-SourceContains $phoneMakefile '(?s)ProfileSettingsView\.swift.*?ProfileGenerationSettings\.swift.*?ProfileSettingsService\.swift' `
    'The Theos application must compile every Profile settings source file.'
Assert-SourceContains $dashboardViews '(?s)TabView.*?house\.fill.*?ProxyView\(\).*?network.*?ProfilesView\(rollbackTarget:\s*\$rollbackTarget\).*?person\.text\.rectangle\.fill.*?AppsView\(\).*?square\.grid\.2x2\.fill.*?ProfileSettingsView\(\).*?slider\.horizontal\.3' `
    'RootView must expose Home, Apps, Profile, Proxy, and Settings as persistent tabs.'
Assert-SourceContains $dashboardViews '(?s)Button\s*\{\s*tab\s*=\s*3\s*\}.*?Đang áp dụng cho' `
    'The dashboard app summary must open the Apps tab after tab reordering.'
if ($dashboardViews -match 'showProfileSettings|gearshape\.fill|showTargetApps') {
    throw 'Primary APP and Setting navigation must not remain hidden behind dashboard state or toolbar buttons.'
}
Assert-SourceContains $profileSettingsView 'ScrollView' `
    'Profile settings must remain scrollable.'
foreach ($approvedTitle in @('Model, ProductType & Board', 'Phiên bản iOS', 'Nhà mạng, MCC, MNC & quốc gia', 'Tọa độ latitude & longitude', 'Múi giờ')) {
    if ($profileSettingsModel -notmatch [regex]::Escape($approvedTitle)) {
        throw 'Profile settings must provide all five approved random-field toggles in a scrollable screen.'
    }
}
Assert-SourceContains $profileSettingsView '(?s)Picker\("Từ iPhone".*?Picker\("Đến iPhone".*?Picker\("Từ iOS".*?Picker\("Đến iOS"' `
    'Profile settings must provide minimum and maximum pickers for iPhone and iOS.'
if ($profileSettingsView -match 'Button\s*\(\s*"Lưu"') { throw 'Profile settings must auto-save without a Save button.' }
if ($targetAppViews -match 'struct\s+ChangeSheet|Xác nhận Change') {
    throw 'Change must execute directly from the dashboard without a confirmation sheet.'
}
if ($dashboardViews -match 'Button\s*\(\s*"Quay lại bản này"') {
    throw 'Profile cards must not show a separate rollback button.'
}
Assert-SourceContains $phoneMakefile 'H2InstalledAppService\.m' `
    'The Theos application must compile the installed-app bridge.'
Assert-SourceContains $bridgingHeader '#import\s+"H2InstalledAppService\.h"' `
    'Swift must receive the installed-app bridge through the bridging header.'
Assert-SourceContains $installedAppService 'allInstalledApplications' `
    'Installed applications must come from LSApplicationWorkspace on the device.'
Assert-SourceContains $installedAppService '_applicationIconImageForBundleIdentifier:format:scale:' `
    'The installed-app bridge must load each real application icon.'
Assert-SourceContains $backupTypesHeader 'NS_ENUM\s*\(NSInteger,\s*BackupPhase\)' `
    'App data backup must expose a shared phase type.'
Assert-SourceContains $backupTypesHeader 'FOUNDATION_EXPORT\s+NSErrorDomain\s+const\s+BackupErrorDomain\b' `
    'App data backup must expose a shared error domain.'
Assert-SourceContains $backupTypesHeader 'BackupSafeComponent\s*\(NSString\s*\*' `
    'Filesystem consumers must share the backup component validator.'
Assert-SourceContains $backupTypesHeader 'BackupShouldIncludeRelativePath\s*\(NSString\s*\*' `
    'Filesystem consumers must share the backup inclusion policy.'
Assert-SourceContains $phoneMakefile '(?m)^H2PHONE_FILES\s*=.*\bH2AppDataBackupTypes\.m\b' `
    'The Theos application must compile the app data backup policy.'
Assert-SourceContains $installedAppService '(?s)type\s*=\s*\[proxy valueForKey:@"applicationType"\].*?@"backupEligible":\s*@\(BackupIsEligibleApplication\(bundleID,\s*type\)\)' `
    'An installed-app record must compute backup eligibility from its own LaunchServices application type.'
Assert-SourceContains $installedAppService '(?s)if\s*\(!hasSafari\).*?@"backupEligible":\s*@NO' `
    'The synthesized Safari record must be ineligible for app data backup.'
$eligibilityPolicy = [regex]::Match($backupTypes, '(?s)BOOL BackupIsEligibleApplication\(.*?\n\}').Value
Assert-SourceContains $eligibilityPolicy '&&\s*\[applicationType isEqualToString:@"User"\]' `
    'Backup eligibility must require the LaunchServices User application type.'
foreach ($excludedBundleID in @('@"com\.h2phone\.app"', 'LegacyDevBundleID', '@"com\.h2phone\.devicetest"', 'SafariBundleID')) {
    Assert-SourceContains $eligibilityPolicy ("\[bundleID caseInsensitiveCompare:$excludedBundleID\]\s*!=\s*NSOrderedSame") `
        "Backup eligibility must exclude $excludedBundleID regardless of identifier case or application type."
}
Assert-SourceContains $eligibilityPolicy 'BackupSafeComponent\(bundleID\)' `
    'An eligible application must have a filesystem-safe bundle identifier.'
$componentPolicy = [regex]::Match($backupTypes, '(?s)BOOL BackupSafeComponent\(.*?\n\}').Value
Assert-SourceContains $componentPolicy '(?s)component\.length\s*==\s*0.*?isEqualToString:@"\.".*?isEqualToString:@"\.\."' `
    'Backup path components must reject empty names and traversal components.'
Assert-SourceContains $componentPolicy "(?s)character\s*==\s*0.*?character\s*==\s*'/'.*?character\s*==\s*'\\\\'" `
    'Backup path components must reject NUL and both kinds of path separators.'
$relativePathPolicy = [regex]::Match($backupTypes, '(?s)BOOL BackupShouldIncludeRelativePath\(.*?\n\}').Value
Assert-SourceContains $relativePathPolicy '(?s)componentsSeparatedByString:@"/".*?for\s*\(NSString \*component in components\).*?!BackupSafeComponent\(component\)' `
    'Backup paths must validate every raw component before any path normalization.'
Assert-SourceContains $relativePathPolicy 'hasPrefix:@"\.com\.apple\.mobile_container_manager\."' `
    'Login snapshots must exclude iOS container metadata.'
Assert-SourceContains $relativePathPolicy '(?s)isEqualToString:@"tmp".*?isEqualToString:@"library".*?isEqualToString:@"caches"' `
    'Lightweight login snapshots must exclude tmp and Library/Caches.'
Assert-SourceContains $backupService '(?s)static BOOL VisitIncludedEntries.*?contentsOfDirectoryAtURL:directory.*?if \(!BackupShouldIncludeRelativePath\(relative\)\) continue;.*?VisitIncludedEntries\(url, root, handler, error\)' `
    'Backup traversal must recursively visit included directory entries without skipping nested Preferences.'
Assert-SourceContains $backupService '(?s)static BOOL CopyIncluded.*?VisitIncludedEntries\(source, source.*?copyItemAtURL:url toURL:target error:itemError.*?if \(!visited\) return NO' `
    'Copy errors must propagate from the recursive per-entry traversal.'
if ($backupService -match 'NSDirectoryEnumerator|enumeratorAtURL:') {
    throw 'Backup copy and inventory must use the same explicit recursive traversal.'
}
Assert-SourceContains $backupService '(?s)RelativeBackupPath.*?URLByResolvingSymlinksInPath.*?hasPrefix:prefix' `
    'Lightweight copying must retain alias-safe relative path handling.'
Assert-SourceContains $backupService '(?s)FileDigest.*?buffer\[65536\].*?CC_SHA256_Update.*?count < 0.*?CC_SHA256_Final' `
    'Content hashes must stream bounded chunks and report read failures.'
Assert-SourceContains $backupService '(?s)CopyVerified\(.*?ContentInventory\(source.*?CopyIncluded\(source.*?VerifyContent\(destination' `
    'Verified copies must compare destination contents against the pre-copy source inventory.'
Assert-SourceContains $backupService '(?s)@"contentInventory":inventory.*?@"groupInventories":groupInventories' `
    'New manifests must persist main and App Group content inventories.'
Assert-SourceContains $backupService '(?s)dataWithPropertyList:manifest.*?NSPropertyListBinaryFormat_v1_0.*?manifestData writeToURL:manifestURL options:NSDataWritingAtomic.*?manifestURL\.path.*?manifestWriteError\.domain.*?manifestWriteError\.code.*?NSUnderlyingErrorKey' `
    'Backup manifests must use an atomic binary plist write and report the failing destination.'
Assert-SourceContains $backupService '(?s)manifest\[@"contentInventory"\].*?VerifyContent\(payload.*?terminateAndWaitForBundleID:app.lastPathComponent' `
    'Saved snapshot hashes must be checked before restoring live data.'
Assert-SourceContains $backupService '(?s)allowRetainedDirectories && !expected\[path\].*?!\[path containsString:@"/"\].*?@"directory"' `
    'Restore verification may retain only top-level directories, not unexpected files or descendants.'
Assert-SourceContains $backupService '(?s)static void LogStateFiles.*?@"mmkv".*?@"\.crc".*?@"library/preferences/".*?entry\[@"bytes"\].*?entry\[@"sha256"\]' `
    'State-file diagnostics must include MMKV, CRC and Preferences paths with sizes and hashes, not file contents.'
Assert-SourceContains $backupService '(?s)static void LogPreferences.*?NSFileReadNoSuchFileError.*?NSFileTypeSymbolicLink.*?destinationOfSymbolicLinkAtPath:.*?return;.*?contentsOfDirectoryAtPath:.*?enumeration error=.*?Preferences diagnostic entry:' `
    'Preferences diagnostics must distinguish missing paths and errors, report links without traversing them, and list directory entries.'
Assert-SourceContains $backupService '(?s)CopyVerified\(.*?LogPreferences\(source, restoring \? @"restore/payload" : @"backup/live"\).*?VerifyContent\(destination.*?LogPreferences\(destination, restoring \? @"restore/live" : @"backup/payload"\)' `
    'Preferences diagnostics must inspect the source before copying and the destination after successful verification.'
Assert-SourceContains $backupService '(?s)moveItemAtURL:source toURL:destination.*?Backup slot promoted: staging=%@ -> profile slot=%@' `
    'Promotion diagnostics must identify the actual source and destination after a successful move.'
Assert-SourceContains $containerResolver '(?s)applicationProxyForIdentifier:.*?isInstalled.*?applicationIdentifier.*?applicationType.*?BackupIsEligibleApplication\(bundleID,\s*applicationType\)' `
    'Container lookup must require the requested installed LaunchServices proxy and recheck User application eligibility.'
Assert-SourceContains $containerResolver '(?s)dataContainerURLForBundleID:.*?eligibleApplicationProxyForBundleID:.*?dataContainerURL.*?if\s*\(!containerURL\)' `
    'Container resolution must reject missing proxies and missing or invalid data containers.'
Assert-SourceContains $containerResolver '(?s)URLByStandardizingPath.*?realpath\(.*?S_ISDIR\(.*?stringByDeletingLastPathComponent\]\s+isEqualToString:ApplicationDataRoot\]' `
    'The resolved data container must be a canonical directory immediately under the canonical application data root.'
Assert-SourceContains $containerResolver 'ApplicationDataRoot\s*=\s*@"/private/var/mobile/Containers/Data/Application"' `
    'Application data container resolution must be limited to the mobile application data root.'
Assert-SourceContains $containerResolver '(?s)realpath\(originalPath,\s*resolved\).*?!\[standardPath isEqualToString:path\]' `
    'Container path normalization must not change the directory addressed by the original LaunchServices URL.'
Assert-SourceContains $processController '(?s)terminateAndWaitForBundleID:.*?bundleURLForBundleID:.*?terminateApplication:forReason:andReport:withDescription:' `
    'FrontBoard termination must be limited to the freshly verified eligible application.'
Assert-SourceContains $containerResolver '(?s)bundleURLForBundleID:.*?@"plugInKitPlugins".*?!\[plugins isKindOfClass:NSArray\.class\].*?for\s*\(id plugin in plugins\).*?!\[pluginURL\.path hasPrefix:bundlePrefix\]' `
    'Process verification must reject a missing plugin inventory or an extension outside the checked bundle.'
Assert-SourceContains $processController 'dlopen\("/System/Library/PrivateFrameworks/FrontBoardServices\.framework/FrontBoardServices"' `
    'FrontBoardServices must be loaded at runtime.'
Assert-SourceContains $processController '(?s)dlsym\(RTLD_DEFAULT,\s*"proc_listallpids"\).*?dlsym\(RTLD_DEFAULT,\s*"proc_pidpath"\).*?count\s*>=\s*capacity.*?processPath.*?hasPrefix:bundlePrefix' `
    'The process inventory must cover extension and helper executables in the selected bundle and reject a truncated inventory.'
Assert-SourceContains $processController '(?s)if\s*\(length\s*<=\s*0\).*?errno\s*==\s*ESRCH.*?continue;.*?AppProcessInventoryUnavailable' `
    'A process with unknown identity must prevent quiescence unless it exited during enumeration.'
Assert-SourceContains $processController '(?s)terminateAndWaitForBundleID:.*?dataContainerURLForBundleID:.*?!ContainerFingerprint\(.*?AppProcessObservationUnavailable.*?objc_msgSend\)\(service,\s*terminate,' `
    'Container observation must be preflighted before requesting shutdown.'
Assert-SourceContains $processController '(?s)SignalVerifiedApplication.*?proc_pidpath.*?hasPrefix:bundlePrefix.*?kill\(pid,\s*signal\).*?SIGTERM.*?TerminationForceDelay.*?SIGKILL' `
    'FrontBoard termination must fall back to verified TERM/KILL signals when a target app ignores the request.'
Assert-SourceContains $processController '(?s)BundleSupportsBackgroundObservation\(.*?Info\.plist.*?O_NOFOLLOW_ANY.*?NSPropertyListSerialization.*?CFBundleIdentifier.*?UIBackgroundModes.*?BGTaskSchedulerPermittedIdentifiers.*?!\[modes isKindOfClass:NSArray\.class\].*?return NO;' `
    'Background metadata must be readable for the exact bundle and reject malformed mode declarations.'
if ($processController -match '\[modes count\]\s*!=\s*0') {
    throw 'Declared background modes alone must not reject an app after process and container quiescence are verified.'
}
Assert-SourceContains $processController 'if\s*\(childScope\s*==\s*ContainerCachesDirectory\s*\|\|\s*childScope\s*==\s*ContainerTemporaryDirectory\)\s*continue;' `
    'Login snapshot observation must not repeatedly traverse disposable caches.'
Assert-SourceContains $processController '(?s)terminateAndWaitForBundleID:.*?NSError \*failure = nil;.*?@autoreleasepool.*?failure = localError;.*?\*error = failure' `
    'Process-termination errors must remain alive after its autorelease pool drains.'
if ($processController -match 'IsBackgroundURLSessionArtifact') {
    throw 'Stale URLSession artifacts in excluded volatile paths must not reject backup preflight.'
}
Assert-SourceContains $processController '(?s)childScope\s*=\s*ChildDirectoryScope\(scope, entry->d_name\);.*?childScope != ContainerOtherDirectory\s*&&\s*!S_ISDIR\(attributes\.st_mode\)\) return nil;' `
    'Observation must reject symlinks and non-directories at known URLSession artifact parents.'
Assert-SourceContains $processController '(?s)terminateAndWaitForBundleID:.*?!BundleSupportsBackgroundObservation\(bundleURL,\s*bundleID\).*?AppProcessObservationUnavailable.*?for\s*\(NSString \*extensionID in extensionURLs\).*?!BundleSupportsBackgroundObservation\(extensionURLs\[extensionID\],\s*extensionID\).*?AppProcessObservationUnavailable.*?FrontBoardService\(' `
    'Main app and extension background-mode declarations must be checked before any shutdown request.'
Assert-SourceContains $processController '(?s)DirectoryFingerprint\(.*?readdir\(.*?fstatat\([^\n]*AT_SYMLINK_NOFOLLOW\).*?openat\([^\n]*O_DIRECTORY\s*\|\s*O_NOFOLLOW' `
    'The container fingerprint must read descriptor-relative metadata without following symlinks.'
Assert-SourceContains $processController '(?s)inventory\s*==\s*AppProcessInventoryEmpty\s*&&\s*applicationPID\s*<=\s*0.*?ContainerFingerprint\(.*?!\[fingerprint isEqual:stableFingerprint\].*?stableSince\s*=\s*observedAt.*?stableSamples\s*=\s*1.*?stableSamples\s*>=\s*QuiescenceMinimumSamples.*?observedAt\s*-\s*stableSince\s*>=\s*QuiescenceObservationWindow.*?finalInventory\s*=\s*InventoryForBundlePrefix\(.*?finalPID\s*=.*?finalInventory\s*==\s*AppProcessInventoryEmpty\s*&&\s*finalPID\s*<=\s*0' `
    'Matching complete fingerprints must precede the terminal extension inventory and main PID lookup.'
$finalObservation = [regex]::Match($processController, '(?s)finalInventory\s*=\s*InventoryForBundlePrefix\(.*?return YES;').Value
if (!$finalObservation -or $finalObservation -match 'ContainerFingerprint\(') {
    throw 'A full container walk after the terminal process scan leaves relaunches unobserved.'
}
Assert-SourceContains $processController '(?s)EVFILT_VNODE.*?kevent\(.*?fstat\(descriptor,.*?isEqual:ObservedMetadata.*?DirectoryFingerprint\(.*?watchDescriptor:fcntl\(descriptor, F_DUPFD_CLOEXEC, 0\).*?readdir\(.*?openat\(descriptor, entry->d_name, O_EVTONLY \| O_SYMLINK.*?watchDescriptor:leafFD.*?DirectoryFingerprint\(childFD,.*?watch\)' `
    'Register root, directory, regular-file and symlink vnodes before accepting their sampled metadata.'
$terminationBody = [regex]::Match($processController, '(?s)terminateAndWaitForBundleID:(?<body>.*?)\n\}\n\n@end').Groups['body'].Value
if ($terminationBody -match 'ContainerWatch\s+\*|pollChanges|installWatch') {
    throw 'App quiescence must not allocate per-file kqueue watchers that can exhaust descriptors.'
}
Assert-SourceContains $terminationBody '(?s)ContainerFingerprint\([^;]*nil\).*?stableSamples\s*>=\s*QuiescenceMinimumSamples.*?finalInventory.*?finalPID.*?if\s*\(finalSampleEmpty\)\s*return YES;' `
    'Repeated stable fingerprints and a final empty process scan must decide app quiescence.'
Assert-SourceContains $processController '(?s)audit_token_t token\s*=\s*\[handle auditToken\].*?hasPrefix:extensionPrefix.*?processInstance\s*=\s*@\[@\(pid\),\s*\[NSData dataWithBytes:&token length:sizeof\(token\)\]\].*?containsObject:processInstance.*?execute:.*?addObject:processInstance' `
    'Extension shutdown deduplication must bind the verified audit token to the PID.'
Assert-SourceContains $containerResolver '(?s)@"plugInKitPlugins".*?@"bundleIdentifier".*?extensionURLs\[extensionBundleID\]\s*=\s*pluginURL' `
    'Each verified extension must be tracked by its own installed bundle identifier and directory.'
Assert-SourceContains $processController '(?s)if\s*\([^\n]*applicationPID[^\n]*\)\s*\{.*?requestedTermination\s*=\s*YES;.*?for\s*\(NSNumber \*extensionPID in runningExtensions\).*?RequestExtensionTermination\(' `
    'Each observed extension must get a shutdown request even when the main app is already stopped.'
Assert-SourceContains $processController '(?s)proc_pidpath_audittoken.*?hasPrefix:extensionPrefix.*?predicateMatchingHandle:.*?initWithPredicate:context:.*?execute:error:' `
    'Extension shutdown must bind a verified extension path to a RunningBoard process handle.'
Assert-SourceContains $processController '(?s)BOOL forceExtension =.*?TerminationForceDelay.*?BOOL requested = RequestExtensionTermination\(.*?\(!requested \|\| forceExtension\).*?SignalVerifiedApplication\(extensionPID.intValue, extensionPrefix, forceExtension \? SIGKILL : SIGTERM\).*?InventoryForBundlePrefix\(.*?AppProcessInventoryUnavailable\s*&&\s*!\[remainingExtensions\[extensionPID\]\s+isEqual:extensionID\].*?continue;.*?AppProcessTerminationUnavailable' `
    'Extension shutdown must fall back to verified signals, escalate after the grace period, and reconcile process exit before failing.'
Assert-SourceContains $processController '(?s)while\s*\(clock\.systemUptime\s*<\s*deadline\).*?currentBundleURL\s*=\s*\[resolver bundleURLForBundleID:.*?InventoryForBundlePrefix\(.*?AppProcessInventoryEmpty.*?AppProcessTimedOut' `
    'Quiescence must take a fresh process inventory after LaunchServices revalidation and before the monotonic timeout.'
foreach ($sourceFile in @('H2AppContainerResolver', 'H2AppProcessController')) {
    Assert-SourceContains $phoneMakefile ("(?m)^H2PHONE_FILES\s*=.*\b$sourceFile\.m\b") `
        "The Theos application must compile $sourceFile."
}
if ($phoneMakefile -match '(?m)^H2_PRIVATE_FRAMEWORKS\s*=.*\bFrontBoardServices\b') {
    throw 'The application must avoid a hard FrontBoardServices link.'
}
Assert-SourceContains $swiftFactory 'InstalledAppDeviceService\s*\(' `
    'The packaged SwiftUI app must use the real installed-app service.'
if ($targetAppModel -match 'iconPNGData') {
    throw 'TargetApp must not retain icon PNG data across every app-state publication.'
}
Assert-SourceContains $targetAppViews '(?s)iconData\(bundleID:.*?H2InstalledAppService\.iconPNGData\(forBundleID:' `
    'App icons must load on demand only when their row appears.'
Assert-SourceContains $targetAppModel '(?s)static\s+func\s+==.*?id\s*==.*?fakeInfo.*?backupData' `
    'TargetApp equality must compare lightweight app state instead of PNG bytes.'
Assert-SourceContains $targetAppModel '(?s)func\s+hash\(into.*?id.*?fakeInfo.*?backupData' `
    'TargetApp hashing must exclude large icon PNG data.'
Assert-SourceContains $targetAppViews '\.task\s*\{\s*await\s+store\.discover' `
    'The target-app tab must discover installed apps when it opens.'
Assert-SourceContains $targetAppViews 'AppIconView\s*\(app:\s*app\)' `
    'Target app cards must render a reusable real-icon view.'
Assert-SourceContains $targetAppViews '(?s)actor\s+AppIconLoader.*?NSCache<NSString,\s*UIImage>' `
    'Decoded application icons must be cached across app-row updates.'
Assert-SourceContains $targetAppViews '(?s)struct\s+AppIconView.*?@State\s+private\s+var\s+decodedIcon:\s*UIImage\?.*?AppIconLoader\.shared\.image' `
    'Application icons must decode through the bounded asynchronous loader.'
Assert-SourceContains $targetAppViews '(?s)kCGImageSourceThumbnailMaxPixelSize.*?CGImageSourceCreateThumbnailAtIndex' `
    'Application icons must be downsampled instead of decoding full PNG images.'
Assert-SourceContains $targetAppViews 'kCGImageSourceThumbnailMaxPixelSize:\s*108' `
    'Application icon thumbnails must match the 54-point row icon at 2x scale.'
Assert-SourceContains $targetAppViews '(?s)struct\s+AppRow:\s*View.*?let\s+onFakeInfoChange:\s*\(Bool\)\s*->\s*Void.*?let\s+onBackupChange:\s*\(Bool\)\s*->\s*Void' `
    'App rows must update each setting through a narrow value callback instead of returning stale app copies.'
Assert-SourceContains $swiftStore '(?s)func\s+setFakeInfo\(_\s+enabled:\s*Bool,\s*for\s+bundleID:\s*String\).*?fakeInfo\s*!=\s*enabled.*?apps\[index\]\.fakeInfo\s*=\s*enabled.*?func\s+setBackupEnabled' `
    'Rapid app toggles must update the latest stored field by bundle ID and ignore duplicate values.'
Assert-SourceContains $swiftStore '(?s)fakeInfoUpdateTasks.*?scheduleFakeInfoUpdate.*?Task\.sleep\(nanoseconds:\s*250_000_000\).*?Task\.checkCancellation.*?deviceService\.setFakeInfo' `
    'Rapid Fake Info toggles must debounce native configuration writes and apply only the final value.'
Assert-SourceContains $targetAppViews '(?s)totalCostLimit\s*=\s*4\s*\*\s*1024\s*\*\s*1024.*?decodedByteCost\s*=\s*108\s*\*\s*108\s*\*\s*4.*?autoreleasepool' `
    'Fast app-list scrolling must bound decoded icon memory by bitmap cost and release temporary image objects promptly.'
Assert-SourceContains $swiftStore '(?s)func\s+setBackupEnabled.*?if\s+enabled\s*\{\s*scheduleDataSizeLoad.*?func\s+scheduleDataSizeLoad.*?deviceService\.dataSize' `
    'App data size must be calculated only after Backup & Clear is enabled.'
Assert-SourceContains $targetAppViews '(?s)if\s*!app\.backupData\s*\{\s*return\s*"Dữ liệu: Chưa xác định"\s*\}.*?"Đang tính dung lượng' `
    'Apps without Backup & Clear must keep the unknown-size label while selected apps show background progress.'
Assert-SourceContains $installedAppService '(?s)dataSizeForBundleID.*?H2AppContainerResolver.*?includedDataSizeAtURL' `
    'Installed-app data sizing must resolve verified data and App Group containers.'
Assert-SourceContains $activationService '(?s)setAppEnabled:.*?@try.*?H2ConfigManager\s+sharedManager.*?@catch\s*\(NSException.*?return\s+NO' `
    'Fake Info native exceptions must return an error instead of terminating H2.'
if ([regex]::Match($targetAppViews, '(?s)struct\s+AppRow:\s*View(?<body>.*?)struct\s+AppIconView').Groups['body'].Value -match '@EnvironmentObject') {
    throw 'AppRow must not subscribe to all H2Store publications.'
}
if ($targetAppViews -match 'if\s+let\s+data\s*=\s*app\.iconPNGData,\s*let\s+image\s*=\s*UIImage\(data:') {
    throw 'AppIconView body must not synchronously decode PNG data during every toggle update.'
}
if ($targetAppViews -match 'Task\.detached') {
    throw 'Fast scrolling must not leave uncancellable detached icon decodes running.'
}
Assert-SourceContains $targetAppViews '(?s)actor\s+AppIconLoader.*?Task\.isCancelled.*?decodeIcon.*?Task\.isCancelled' `
    'The icon loader must skip queued and completed work after row cancellation.'
Assert-SourceContains $installedAppService '(?s)thumbnailPNGDataForImage.*?UIGraphicsImageRenderer.*?CGSizeMake\(60,\s*60\)' `
    'On-demand installed app icons must use small thumbnails instead of full images.'
if ([regex]::Match($installedAppService, '(?s)installedApplications(?<body>.*?return\s+items)').Groups['body'].Value -match 'iconPNGDataForBundleID') {
    throw 'Installed app discovery must not eagerly load every app icon.'
}
if ($targetAppViews -match 'AppDetailView|sheet\(item:\s*\$detail\)|chevron\.right') {
    throw 'The APP list must not retain redundant detail navigation.'
}
Assert-SourceContains $dashboardViews '(?s)struct\s+ProfilesView.*?profile\.id\s*!=\s*store\.activeID.*?!profile\.isOriginal.*?profilePendingDeletion\s*=\s*profile.*?trash\.fill' `
    'Profile history must expose a visible delete button for deletable profiles.'
if ($dashboardViews -match 'swipeActions') { throw 'Profile deletion must not require a horizontal swipe.' }
Assert-SourceContains $swiftStore '(?s)func\s+deleteProfile.*?profile\.id\s*!=\s*activeID.*?!profile\.isOriginal' `
    'Profile deletion must protect the active and original profiles.'
Assert-SourceContains $deviceProfileModel 'struct\s+ProfileAppBackup:.*?Identifiable.*?Hashable' `
    'Profile snapshots must model each backed-up application.'
Assert-SourceContains $targetAppModel 'var\s+isSelected:\s*Bool\s*\{\s*fakeInfo\s*\|\|\s*backupData\s*\}' `
    'Target-app selection must depend only on Fake Info or Backup and Clean.'
if ($targetAppModel -match 'resetOnChange') { throw 'The separate resetOnChange model option must be removed.' }
Assert-SourceContains $targetAppViews 'title:\s*"Backup\s*&' `
    'The app UI must present the combined Backup and Clean choice.'
Assert-SourceContains $targetAppViews '(?s)title:\s*"Backup\s*&.*?\.disabled\(!app\.backupEligible\)' `
    'Backup and Clean must be enabled only for eligible user apps.'
$rollbackBody = [regex]::Match($targetAppViews, '(?s)struct\s+RollbackSheet(?<body>.*?)struct\s+EmptyState').Groups['body'].Value
if ($rollbackBody) { throw 'Rollback confirmation must use the lightweight native alert instead of a custom sheet.' }
Assert-SourceContains $dashboardViews '(?s)\.alert\(\s*"Quay.*?Profile\?".*?presenting:\s*rollbackTarget.*?Button\("H.*?y",\s*role:\s*\.cancel\).*?Button\("Backup\s*\x26\s*quay.*?"\).*?store\.restore\(profile,\s*backupCurrent:\s*true\).*?profile\.name.*?profile\.model.*?profile\.ios' `
    'Rollback must use the same native confirmation style as profile deletion and retain backup-first restore.'
if ($targetAppViews -match 'Reset Data on Change|resetOnChange|Reset không có backup') {
    throw 'The app UI must not expose a separate or unsafe reset option.'
}
Assert-SourceContains $deviceProfileModel 'var\s+backedUpApps:\s*\[ProfileAppBackup\]' `
    'Each profile must retain its backup application manifest.'
Assert-SourceContains $deviceProfileModel 'struct\s+ProfileAppBackup:.*?Codable' `
    'Profile backup manifests must support durable history persistence.'
Assert-SourceContains $deviceProfileModel 'struct\s+DeviceProfile:.*?Codable' `
    'Device profiles must support durable history persistence.'
Assert-SourceContains $generatedDeviceProfile 'struct\s+GeneratedDeviceProfile:.*?Codable' `
    'Generated profile runtime values must support durable history persistence.'
Assert-SourceContains $profileHistoryService '(?s)struct\s+StoredProfileHistory:\s*Codable.*?profiles:\s*\[DeviceProfile\].*?activeID:\s*UUID.*?UserDefaults.*?JSONDecoder.*?JSONEncoder' `
    'Profile history and the active profile must be persisted together in UserDefaults.'
Assert-SourceContains $swiftStore '(?s)historyService\.load\(\).*?saved\.profiles.*?saved\.activeID.*?func\s+persistHistory\(\).*?historyService\.save' `
    'H2Store must restore durable profile history and expose one persistence path.'
Assert-SourceContains $targetAppPreferencesService '(?s)protocol\s+TargetAppPreferencesService.*?loadBackupBundleIDs\(\).*?saveBackupBundleIDs.*?UserDefaults.*?Set<String>' `
    'Backup and Clear selections must have a durable bundle-ID preference store.'
Assert-SourceContains $swiftStore '(?s)func\s+setBackupEnabled.*?saveBackupBundleIDs.*?func\s+discover\(\).*?loadBackupBundleIDs.*?backupEligible.*?backupData\s*=\s*true' `
    'H2Store must save backup toggles and restore only eligible selections after discovery.'
Assert-SourceContains $swiftStore '(?s)deleteProfile.*?persistHistory\(\).*?func\s+change.*?persistHistory\(\).*?func\s+restore.*?persistHistory\(\)' `
    'Every profile mutation must save history and the active profile.'
$profilesViewBody = [regex]::Match($dashboardViews, '(?s)struct\s+ProfilesView(?<body>.*?)#if\s+DEBUG').Groups['body'].Value
if ($profilesViewBody -match '\.onTapGesture') { throw 'Profile history rows must not mix a parent tap gesture with the nested delete button.' }
Assert-SourceContains $profilesViewBody '(?s)ForEach\(filtered\).*?Button\s*\{\s*rollbackTarget\s*=\s*profile.*?Button\s*\{\s*profilePendingDeletion\s*=\s*profile' `
    'Profile restore and deletion must use separate buttons so scrolling cannot trigger competing alerts.'
Assert-SourceContains $profilesViewBody '(?s)navigationTitle\(.*?\).*?navigationBarTitleDisplayMode\(\.inline\).*?searchable\(\s*text:\s*\$query,\s*placement:\s*\.navigationBarDrawer\(displayMode:\s*\.always\)' `
    'Profile history must reserve a stable navigation row for search instead of overlapping the title during transition.'
Assert-SourceContains $dashboardViews '(?s)NavigationStack\s*\{\s*ProfilesView\(rollbackTarget:\s*\$rollbackTarget\)\s*\}.*?tabItem\s*\{\s*Label\("Profile"' `
    'Full profile history must remain reachable from its dedicated tab.'
Assert-SourceContains $dashboardViews '(?s)struct\s+RootView:\s*View.*?TabView\(selection:\s*\$tab\).*?\.task\s*\{\s*await\s+store\.discoverIfNeeded\(\)\s*\}' `
    'RootView must discover installed apps on first launch so the dashboard selection summary is populated.'
if ($targetAppViews -match 'navigationBarLeading.*?dismiss\(\)') {
    throw 'The APP tab must not render modal close controls.'
}
Assert-SourceContains $dashboardViews '(?s)struct\s+DashboardView.*?NavigationStack\s*\{.*?ToolbarItem\s*\(placement:\s*\.principal\)' `
    'The dashboard must use a compact centered navigation header.'
Assert-SourceContains $dashboardViews '(?s)ToolbarItem\s*\(placement:\s*\.principal\).*?H2BrandIcon\(\).*?frame\(width:\s*28,\s*height:\s*28\).*?Text\("H2PHONE"\)' `
    'The dashboard header must show the small cat icon beside H2.'
Assert-SourceContains $dashboardViews 'Text\("Đang có \\\(store\.profiles\.count\) profile"\)\.font\(\.subheadline\.bold\(\)\)' `
    'The dashboard must show the saved profile count in a static summary section.'
if ($dashboardViews -match 'Tổng số profile đã lưu') {
    throw 'The dashboard profile count must stay on one line without a redundant subtitle.'
}
if ($dashboardViews -match 'Button\s*\{\s*tab\s*=\s*2\s*\}') {
    throw 'The dashboard profile count must remain informational instead of acting as tab navigation.'
}
if ($dashboardViews -match 'frame\(width:\s*76,\s*height:\s*76\)') {
    throw 'The dashboard scroll content must not repeat the large app logo.'
}
Assert-SourceContains $dashboardViews '(?s)Bundle\.main\.path\(forResource:\s*"Icon-1024",\s*ofType:\s*"png"\).*?UIImage\(contentsOfFile:' `
    'The dashboard brand icon must load the loose Theos PNG directly from the app bundle.'
$appRowBody = [regex]::Match($targetAppViews, '(?s)struct\s+AppRow:\s*View(?<body>.*?)actor\s+AppIconLoader').Groups['body'].Value
if ($appRowBody -match 'H2Card|\.shadow\s*\(') {
    throw 'Long target-app lists must use a lightweight row surface without card shadows.'
}
Assert-SourceContains $appRowBody '(?s)\.padding\(16\).*?\.background\(Color\.white.*?RoundedRectangle.*?\.overlay' `
    'Each lightweight target-app row must keep a solid card surface and subtle border.'
Assert-SourceContains $targetAppViews '(?s)struct\s+AppSettingToggle.*?VStack\(alignment:\s*\.leading.*?\.layoutPriority\(1\).*?Toggle\("",\s*isOn:\s*\$isOn\).*?\.fixedSize\(horizontal:\s*true,\s*vertical:\s*false\).*?\.padding\(\.trailing,\s*2\)' `
    'App toggles must preserve their full switch width and inset it from the row edge.'
Assert-SourceContains $targetAppViews '(?s)LazyVGrid\(columns:\s*filterColumns.*?ForEach\(AppFilter\.allCases' `
    'Target-app filters must use a small-screen-friendly grid.'
Assert-SourceContains $swiftDeviceService '(?s)withCheckedContinuation.*?DispatchQueue\.global\(qos:\s*\.userInitiated\)\.async.*?installedApplications\(\)' `
    'Installed-app discovery and icon processing must run away from the main animation thread.'
Assert-SourceContains $swiftDeviceService '(?s)func\s+change\(to\s+name:\s*String,\s*currentProfile:\s*DeviceProfile,\s*apps:\s*\[TargetApp\],\s*settings:\s*ProfileGenerationSettings,\s*progress:.*?\).*?generator\.generate\(settings:\s*settings\).*?H2ProfileActivationService\.activateProfile' `
    'Change must generate a coherent profile from settings and activate it through the native bridge.'
Assert-SourceContains $backupService '(?s)promoteBackupFromProfileID.*?moveItemAtURL:destination\s+toURL:previous.*?moveItemAtURL:source\s+toURL:destination.*?moveItemAtURL:previous\s+toURL:destination' `
    'Stable profile backup promotion must preserve and recover the previous slot on replacement failure.'
Assert-SourceContains $swiftDeviceService '(?s)struct\s+ProfileRestoreService.*?func\s+run.*?backupAndClean.*?activate\(profile\).*?hasBackup.*?rollbackProfileID\(profile\.id\.uuidString,\s*failureMessage:.*?transaction\.finish' `
    'Restore must activate the target profile before restoring its app-data slot.'
Assert-SourceContains $activationService '(?s)restoreOriginal.*?H2ConfigManager\s+sharedManager.*?restoreOriginal' `
    'Returning to the original profile must disable the generated fake runtime state.'
Assert-SourceContains $swiftDeviceService 'struct\s+SendableBackupRecord:\s*Sendable' `
    'Native backup dictionaries must be converted to a Sendable Swift value before leaving background work.'
Assert-SourceContains $swiftDeviceService '(?s)typealias\s+DeviceOperationProgress\s*=\s*@MainActor\s+@Sendable.*?class\s+SendableProgressRelay:\s*@unchecked\s+Sendable.*?Task\s*\{\s*@MainActor.*?handler\(message\)' `
    'Background native backup milestones must cross into UI state through a Sendable main-actor relay.'
Assert-SourceContains $swiftDeviceService '(?s)func\s+change\(.*?progress:\s*@escaping\s+DeviceOperationProgress.*?backupAndCleanBundleIDs\(.*?progress:\s*\{\s*message\s+in\s+relay\.report\(message\).*?relay\.report\("Đang áp dụng profile' `
    'Change must report native backup and activation milestones to the loading UI.'
Assert-SourceContains $swiftDeviceService '(?s)func\s+restore\(.*?progress:\s*@escaping\s+DeviceOperationProgress.*?relay\.report\("Đang áp dụng cấu hình.*?relay\.report\("Đang khôi phục' `
    'Restore must report target-data and profile-activation milestones to the loading UI.'
Assert-SourceContains $swiftDeviceService 'records\.compactMap\s*\{\s*record\s*->\s*ProfileAppBackup\?' `
    'The shared backup transaction must expose its optional compactMap result type explicitly.'
Assert-SourceContains $swiftDeviceService '(?s)backupAndCleanBundleIDs.*?nativeRecords\.compactMap.*?SendableBackupRecord' `
    'Detached backup work must not return Objective-C AnyHashable dictionaries across concurrency boundaries.'
Assert-SourceContains $backupService '(?s)SetFailureMessage.*?backupAndCleanBundleIDs:.*?failureMessage:.*?@try.*?@catch\s*\(NSException' `
    'The Swift backup boundary must normalize malformed NSError objects and Objective-C exceptions into strings.'
Assert-SourceContains $swiftDeviceService '(?s)case\s+nativeFailure\(String\).*?backupAndCleanBundleIDs.*?failureMessage:.*?DeviceServiceError\.nativeFailure' `
    'Swift must consume native failure strings instead of auto-bridging NSError pointers.'
Assert-SourceContains $generatedDeviceProfile 'struct\s+GeneratedDeviceProfile:.*?Equatable.*?Hashable.*?Sendable' `
    'Generated profile values captured by detached work must be Sendable.'
Assert-SourceContains $swiftStore '(?s)deviceService\.change\(.*?to:\s*name.*?currentProfile:\s*currentProfile.*?apps:\s*selectedApps.*?settings:\s*generationSettings.*?progress:' `
    'H2Store must pass persisted generation settings into Change.'
Assert-SourceContains $swiftStore '(?s)deviceService\.change\(.*?progress:\s*\{\s*\[weak self\]\s+message\s+in\s+self\?\.operation\s*=\s*\.loading\(message\).*?deviceService\.restore\(.*?progress:\s*\{\s*\[weak self\]\s+message\s+in\s+self\?\.operation\s*=\s*\.loading\(message\)' `
    'H2Store must display coarse native milestones for both Change and Restore.'
Assert-SourceContains $dashboardViews '(?s)struct\s+DashboardView.*?@State\s+private\s+var\s+isChanging.*?Button.*?isChanging\s*=\s*true.*?store\.change\(name:\s*store\.nextName\).*?\.disabled\(store\.apps\.filter\(\\\.fakeInfo\)\.isEmpty\s*\|\|\s*isChanging\)' `
    'Dashboard Change must execute immediately with the next automatic name and reject duplicate submissions.'
Assert-SourceContains $swiftStore '(?s)func\s+change\(name:\s*String\)\s+async\s*->\s*Bool.*?return\s+true.*?return\s+false' `
    'H2Store change must report completion to the direct dashboard action.'
$keychainProfile = Get-Content (Join-Path $repoRoot 'Tweak/KeychainProfile.m') -Raw -ErrorAction SilentlyContinue
Assert-SourceContains $keychainProfile '(?s)KeychainQueryForProfile.*?kSecClassGenericPassword.*?kSecAttrService.*?KeychainNamespace' `
    'Generic-password Keychain operations must be isolated by the active profile namespace.'
Assert-SourceContains $keychainProfile '(?s)kSecClassGenericPassword.*?kSecAttrService.*?kSecAttrAccount.*?if\s*\(!service\.length\s*&&\s*!account\.length\).*?@"default"' `
    'Account-only generic-password queries must not be forced into a fake default service.'
Assert-SourceContains $keychainProfile '(?s)kSecClassInternetPassword.*?kSecAttrServer.*?KeychainNamespace' `
    'Internet-password Keychain operations must be isolated by the active profile namespace.'
Assert-SourceContains $keychainProfile '(?s)kSecClassInternetPassword.*?kSecAttrServer.*?kSecAttrAccount.*?if\s*\(!server\.length\s*&&\s*!account\.length\).*?@"default"' `
    'Account-only internet-password queries must not be forced into a fake default server.'
Assert-SourceContains $keychainProfile '(?s)KeychainUpdateAttributesForProfile.*?kSecAttrService.*?kSecAttrServer.*?KeychainNamespace' `
    'Keychain updates that replace service or server attributes must remain in the active profile namespace.'
Assert-SourceContains $keychainProfile '(?s)KeychainNamespacedData.*?kSecAttrApplicationTag.*?kSecClassKey.*?ScopeApplicationTag' `
    'Permanent cryptographic keys must be isolated by profile application tags.'
Assert-SourceContains $keychainProfile '(?s)KeyCreationParametersForProfile.*?ScopeApplicationTag.*?kSecPrivateKeyAttrs.*?kSecPublicKeyAttrs.*?ScopeApplicationTag' `
    'SecKey creation parameters must namespace nested permanent-key attributes.'
Assert-SourceContains $keychainProfile '(?s)KeychainResultForProfile.*?NSArray.*?kSecAttrService.*?kSecAttrServer.*?kSecAttrAccount.*?RemoveKeychainNamespace.*?kSecAttrApplicationTag' `
    'Keychain attribute results must hide internal profile prefixes from the target application.'
Assert-SourceContains $tweak '(?s)%hookf\(OSStatus,\s*SecItemAdd.*?KeychainQueryForProfile.*?%orig.*?%hookf\(OSStatus,\s*SecItemCopyMatching.*?KeychainQueryForProfile' `
    'The tweak must namespace Keychain add and lookup calls for enabled generated profiles.'
Assert-SourceContains $tweak '(?s)SecItemCopyMatching.*?KeychainResultForProfile.*?CFBridgingRetain.*?CFRelease' `
    'Keychain lookup must restore app-visible attributes while preserving Create Rule ownership.'
Assert-SourceContains $tweak '(?s)%hookf\(OSStatus,\s*SecItemUpdate.*?KeychainQueryForProfile.*?%hookf\(OSStatus,\s*SecItemDelete.*?KeychainQueryForProfile' `
    'The tweak must namespace Keychain update and delete calls for enabled generated profiles.'
Assert-SourceContains $tweak '(?s)%hookf\(SecKeyRef,\s*SecKeyCreateRandomKey.*?KeyCreationParametersForProfile.*?%hookf\(OSStatus,\s*SecKeyGeneratePair.*?KeyCreationParametersForProfile' `
    'Modern and legacy permanent-key creation must use the active profile namespace.'
Assert-SourceContains $containerResolver '(?s)/private/var/mobile/Containers/Shared/AppGroup.*?appGroupContainerURLsForBundleID:.*?groupContainerURLs' `
    'App Group containers must be resolved and constrained to the shared AppGroup root.'
Assert-SourceContains $containerResolver '(?s)appGroupContainerURLsForBundleID:.*?@try\s*\{.*?groupContainerURLs.*?@catch\s*\(NSException\s*\*exception\).*?SetContainerError' `
    'Private LaunchServices App Group exceptions must become recoverable backup errors instead of crashing H2.'
Assert-SourceContains $containerResolver '(?s)/private/var/mobile/Containers/Data/PluginKitPlugin.*?extensionDataContainerURLsForBundleID:.*?plugInKitPlugins.*?dataContainerURL' `
    'Extension data containers must be resolved and constrained to the PluginKitPlugin data root.'
Assert-SourceContains $backupService '(?s)appGroupContainerURLsForBundleID:.*?groupPayloads.*?CopyVerified\(groups\[groupID\]' `
    'Profile backups must include verified App Group persistent data.'
Assert-SourceContains $backupService '(?s)manifest\[@"extensionIDs"\].*?extensionDataContainerURLsForBundleID:.*?extensionPayloads.*?CopyVerified' `
    'Restore must remain compatible with legacy extension snapshots.'
Assert-SourceContains $backupService '(?s)backupAndCleanBundleIDs:.*?@try\s*\{.*?@catch\s*\(NSException\s*\*exception\).*?Native backup exception.*?rollbackProfileID' `
    'Native backup exceptions must be converted into recoverable errors instead of aborting H2.'
Assert-SourceContains $phoneAppDelegate '(?s)UncaughtExceptionHandler.*?exception\.name.*?exception\.reason.*?callStackSymbols.*?LastCrashPath.*?NSSetUncaughtExceptionHandler\(&UncaughtExceptionHandler\)' `
    'Uncaught Objective-C exceptions must persist actionable diagnostics for the next launch.'
Assert-SourceContains $phoneAppDelegate '(?s)didFinishLaunchingWithOptions:.*?ConsumeLastCrashDiagnostic.*?UIAlertController.*?Lỗi lần chạy trước' `
    'The next launch must display the persisted crash reason without requiring an Analytics file transfer.'
Assert-SourceContains $backupService '(?s)ReportBackupProgress.*?H2Logger\s+log:.*?LogTypeBackup.*?if\s*\(progress\)\s*progress' `
    'Backup milestones must be persisted before notifying SwiftUI so crash diagnostics retain the last completed phase.'
Assert-SourceContains $releaseWorkflow '(?s)release_version="\$\{GITHUB_REF_NAME#v\}".*?sed -i.*?\^Version:' `
    'Tagged packages must derive Debian Version metadata from the release tag shown by Sileo.'
Assert-SourceContains $releaseWorkflow '(?s)PACKAGE_VERSION="\$release_version".*?THEOS_PACKAGE_BASE_VERSION="\$release_version"' `
    'Theos must receive the release tag version explicitly for both package schemes.'
Assert-SourceContains $h2Message '(?s)enum\s+H2Message.*?static\s+func\s+from.*?DeviceServiceError.*?errorDescription.*?LocalizedError.*?errorDescription.*?isKind\(of:\s*NSError\.self\).*?NSLocalizedDescriptionKey' `
    'SwiftUI must preserve Swift service messages before inspecting bridged native errors.'
Assert-SourceContains $backupService '(?s)rollbackProfileID:.*?H2AppProcessController\s*\*process.*?for\s*\(NSURL\s*\*app\s+in\s+apps\).*?terminateAndWaitForBundleID:app\.lastPathComponent.*?CleanIncluded' `
    'Restoring a profile must close every application found in the target snapshot before replacing its data.'
if ($backupService -match 'H2(?:Reset|Restart)PreferencesCache|F_SETPROTECTIONCLASS|VerifyIncludedTree') {
    throw 'Lightweight login backups must not reintroduce full-backup experiments.'
}
Assert-SourceContains $swiftDeviceService '(?s)func\s+finish\(departingProfileID:.*?bundleIDs\.isEmpty.*?deleteBackup\(forProfileID:\s*stagingID.*?promoteBackup\(fromProfileID:\s*stagingID' `
    'Restore must not promote an empty staging snapshot over the departing profile slot.'
Assert-SourceContains $backupService 'AppQuiescenceTimeout\s*=\s*30\.0' `
    'Large persistent containers must receive enough time for repeated idle fingerprints.'
if ($backupService -match 'terminateAndWaitForBundleID:.*?timeout:8') {
    throw 'Backup and restore must not retain the eight-second quiescence timeout that rejects large app containers.'
}
if ($targetAppViews -match 'Chưa khả dụng trên bản UI') {
    throw 'Change and rollback screens must not show stale blanket-unavailable copy.'
}
Assert-SourceContains $targetAppViews '(?s)ForEach\(filtered\).*?\.listRowSeparator\(\.hidden\).*?List\s*\{' `
    'The target-app screen must use reusable List rows instead of retaining a large custom scroll stack.'
if ($targetAppViews -match 'cachedFiltered|\.onChange\(of:') {
    throw 'The target-app screen must derive its filtered rows directly without maintaining a duplicate app array.'
}
if (Test-Path (Join-Path $repoRoot 'DEV')) {
    throw 'DEV must not be present in the v0.3 source tree.'
}
Assert-SourceContains $rootMakefile 'SUBPROJECTS\s*=\s*App\s+Tweak\s+TunnelDaemon' `
    'The package must build only App, Tweak, and TunnelDaemon.'
if ($phoneMakefile -match 'H2SystemWiFiProxyClient\.m') {
    throw 'The TUN-only app build must not include the removed Wi-Fi proxy client.'
}
Assert-SourceContains $tunnelDaemon 'com\.apple\.net\.utun_control' `
    'The diagnostic daemon must create utun through the Darwin kernel control socket.'
if ($tunnelDaemon -match 'sys/kern_control\.h') {
    throw 'The iPhone SDK does not expose sys/kern_control.h; the daemon must use the ABI shim.'
}
Assert-SourceContains $kernelControlShim "CTLIOCGINFO\s+_IOWR\('N',\s*3" `
    'The kernel-control shim must preserve the Darwin CTLIOCGINFO ABI.'
Assert-SourceContains $tunnelDaemon '(?s)H2RouteForAddress.*?bypassArguments.*?add.*?-host.*?route.*?add.*?0\.0\.0\.0/1.*?128\.0\.0\.0/1' `
    'The TCP phase must bypass the upstream proxy before installing split default routes.'
Assert-SourceContains $tunnelDaemon '(?s)tun2proxy_stop.*?H2CleanupRoutes' `
    'Stopping the engine must restore routes and close utun.'
Assert-SourceContains $tunnelDaemon '--dns virtual' `
    'The fail-closed tunnel must virtualize DNS.'
if ($tunnelDaemon -match '--ipv6-enabled') {
    throw 'The current proxy mode must keep IPv6 disabled and fail it closed.'
}
Assert-SourceContains $tunnelDaemon 'ServerAddresses.*?1\.1\.1\.1' `
    'The tunnel must force the active Wi-Fi resolver onto IPv4 so uncached domains reach virtual DNS.'
Assert-SourceContains $tunnelDaemon '(?s)H2DNSResponseContainsVirtualIPv4.*?0xC6120000U.*?H2WaitForVirtualDNS' `
    'Connect must wait until a random DNS query returns an address from the virtual IPv4 pool.'
Assert-SourceContains $tunnelDaemon '(?s)!H2WaitForVirtualDNS.*?tun2proxy_stop.*?H2CleanupRoutes.*?reply\(NO' `
    'A DNS readiness failure must stop the engine and restore networking instead of reporting connected.'
Assert-SourceContains $tunnelDaemon '(?s)H2CleanupRoutes.*?H2RestoreIPv4DNS' `
    'Disconnecting the tunnel must restore the original Wi-Fi DNS configuration.'
Assert-SourceContains $tunnelDaemon '(?s)add.*?-inet6.*?::/1.*?8000::/1' `
    'IPv6 must be routed into the fail-closed tunnel instead of the physical interface.'
Assert-SourceContains $tunnelMakefile '(?m)^TOOL_NAME\s*=\s*H2TunnelDaemon\s*$' `
    'The root diagnostic daemon must retain its stable executable name.'
Assert-SourceContains $tunnelMakefile '(?m)^ARCHS\s*=\s*arm64\s*$' `
    'The daemon must stay arm64 because the pinned Rust static library has no arm64e slice.'
Assert-SourceContains $tunnelMakefile '(?m)^H2TunnelDaemon_LDFLAGS\s*=\s*-Wl,-force_load,\$\(THEOS_PROJECT_DIR\)/Vendor/Tun2Proxy/lib/libtun2proxy\.a' `
    'The daemon must force-load every Rust object required by the tun2proxy static archive.'
Assert-SourceContains $tunnelManager 'com\.h2phone\.tunnel-daemon' `
    'The app must contact the root TUN daemon through its dedicated Mach service.'
Assert-SourceContains $releaseWorkflow 'https://github\.com/theos/theos\.git' `
    'The release workflow must retain the official Theos checkout for rootless builds.'
Assert-SourceContains $releaseWorkflow 'https://github\.com/(?:RootHide|roothide)/theos\.git' `
    'The release workflow must use RootHide Theos for RootHide builds.'
Assert-SourceContains $releaseWorkflow 'cargo\s+add\s+--manifest-path\s+"\$RUNNER_TEMP/tun2proxy/Cargo\.toml"\s+critical-section@1\.2\.0\s+--features\s+std' `
    'The iOS tun2proxy build must provide the std critical-section implementation required by once_cell.'
Assert-SourceContains $releaseWorkflow 'THEOS_PACKAGE_SCHEME=rootless' `
    'The rootless build must select the rootless package scheme explicitly.'
Assert-SourceContains $releaseWorkflow 'THEOS_PACKAGE_SCHEME=roothide' `
    'The RootHide build must select the roothide package scheme explicitly.'
Assert-SourceContains $releaseWorkflow 'chmod\s+0755\s+layout/DEBIAN/postinst\s+layout/DEBIAN/prerm' `
    'The release workflow must make Debian maintainer scripts executable before packaging.'
Assert-SourceContains $releaseWorkflow 'com\.h2phone\.ios-rootless\.deb' `
    'The rootless release asset must have a stable, distinct filename.'
Assert-SourceContains $releaseWorkflow 'com\.h2phone\.ios-roothide\.deb' `
    'The RootHide release asset must have a stable, distinct filename.'
Assert-SourceContains $releaseWorkflow '(?s)gh release create.*packages/com\.h2phone\.ios-rootless\.deb.*packages/com\.h2phone\.ios-roothide\.deb' `
    'The release command must publish both jailbreak-specific packages.'
Assert-SourceContains $buildDocs '(?s)1\. Update the package version in `control`\..*2\. Commit and push source changes to `develop`\.' `
    'Release instructions must commit the updated package version before tagging.'

Assert-SourceContains $swiftDeviceService 'activateProfile\(generated\.activationPayload\(localization\)' 'New profiles must apply localization.'
Assert-SourceContains $swiftDeviceService 'activateProfile\(generated\.activationPayload\(profile\.localization\)' 'Restored profiles must apply saved localization.'
Assert-SourceContains $tweak '(?s)%hook NSLocale.*?currentLocale.*?preferredLanguages.*?%hook NSTimeZone' 'Expose profile locale, languages and time zone.'
Assert-SourceContains $proxyView '(?s)settings\.host = parsedEndpoint\.host.*?saveConfiguration\(settings\.propertyList.*?host = settings\.host.*?startType\(type, host: host' 'Persist the configured hostname and pass it to each connection.'
Assert-SourceContains $tunnelDaemon '(?s)H2ProxyIPv4\(NSString \*host\).*?inet_pton\(AF_INET.*?ai_family = AF_INET.*?getaddrinfo\(host\.UTF8String.*?freeaddrinfo\(results\).*?inet_ntop\(AF_INET' 'Resolve proxy names to IPv4 and retain numeric input support.'
Assert-SourceContains $tunnelDaemon '(?s)NSString \*host = H2ProxyIPv4\(configuredHost\).*?if \(!host\).*?return;.*?H2RouteForAddress\(host,.*?H2ProxyAddress = host;.*?@"-host", host.*?proxyURL = .*?credentials, host, port' 'Use one resolved IPv4 for routing, cleanup and the proxy engine.'
$applyRegion = [regex]::Match($swiftStore, '(?s)func applyActiveLocalization\(\).*?(?=\n    func )').Value
Assert-SourceContains $profileSettingsView '(?s)Button\("Áp dụng cho profile hiện tại"\).*?store\.applyActiveLocalization\(\)' 'Provide a separate action to apply the selected region.'
Assert-SourceContains $applyRegion '(?s)activeID.*?!profiles\[index\]\.isOriginal.*?var updated = previous.*?updated\.localization = selection' 'Only edit a copy of the active generated profile.'
Assert-SourceContains $applyRegion '(?s)try DeviceProfileActivator.activate\(updated\).*?profiles\[index\] = updated.*?persistHistory\(\).*?catch.*?activate\(previous\)' 'Persist after activation and restore the previous configuration on failure.'
if ($applyRegion -match 'backupAndClean|deviceService\.(change|restore)|profiles\.insert|UUID\(') {
    throw 'Editing the active region must not create profiles or replace application data.'
}
Write-Output 'Source tests passed: 196 assertions.'

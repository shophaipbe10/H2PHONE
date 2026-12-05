$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$required = @(
    'App/main.m', 'App/H2AppDelegate.m', 'Tweak/Tweak.xm',
    'Tweak/WebFingerprint.h', 'Tweak/WebFingerprint.m',
    'Tweak/Hook.plist', 'App/H2ConfigManager.m',
    'Makefile', 'control', 'README.md', 'docs/build-install.md',
    'ProxyHelper/main.m', 'ProxyHelper/Makefile',
    'TunnelProvider/H2PacketTunnelProvider.m', 'TunnelProvider/Makefile',
    'Vendor/Tun2Proxy/include/tun2proxy.h'
)
foreach ($item in $required) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $item))) { throw "Missing: $item" }
}
if (Test-Path -LiteralPath (Join-Path $root 'DEV')) { throw 'DEV must not be present in the v0.3 source tree' }
$filter = Get-Content -Raw -LiteralPath (Join-Path $root 'Tweak/Hook.plist')
if ($filter -notmatch 'com\.apple\.UIKit') { throw 'Missing UIKit application filter' }
$tweak = Get-Content -Raw -LiteralPath (Join-Path $root 'Tweak/Tweak.xm')
if ($tweak -notmatch 'CurrentConfig' -or $tweak -notmatch 'bundleID' -or $tweak -notmatch '\[@"enabled"\]') { throw 'Missing per-app guard' }
$makefile = Get-Content -Raw -LiteralPath (Join-Path $root 'Makefile')
if ($makefile -match '(?m)^SUBPROJECTS\s*=.*\bAgent\b') { throw 'Retired iOS control Agent must not be included in the package build' }
if ($makefile -notmatch '(?m)^SUBPROJECTS\s*=.*\bTunnelProvider\b') { throw 'Authenticated TUN provider must be included in the package build' }
Write-Host 'Structure and per-app guard OK'

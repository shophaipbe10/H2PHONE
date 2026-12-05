param(
    [string]$SourcePath,
    [string]$OSSourcePath,
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $OutputPath) {
    $OutputPath = Join-Path $repoRoot 'H2/Resources/DeviceCatalog.json'
}

$appleDBURL = 'https://api.appledb.dev/device/main.json'
$appleDBOSURL = 'https://api.appledb.dev/ios/iOS/main.json'
$appleDBRepository = 'https://github.com/littlebyteorg/appledb'

if ($SourcePath) {
    $sourceDevices = Get-Content -Raw -LiteralPath $SourcePath | ConvertFrom-Json
}
else {
    Write-Output "Downloading AppleDB device catalog from $appleDBURL"
    $sourceDevices = Invoke-RestMethod -Uri $appleDBURL
}

if ($OSSourcePath) {
    $sourceFirmwares = Get-Content -Raw -LiteralPath $OSSourcePath | ConvertFrom-Json
}
else {
    Write-Output "Downloading AppleDB iOS catalog from $appleDBOSURL"
    $sourceFirmwares = Invoke-RestMethod -Uri $appleDBOSURL
}

function ConvertTo-StringArray {
    param($Value)
    if ($null -eq $Value) { return @() }
    return @($Value | ForEach-Object { [string]$_ } | Where-Object { $_ })
}

function Get-EarliestDate {
    param($Value)
    $dates = @(ConvertTo-StringArray $Value | Sort-Object)
    if ($dates.Count -eq 0) { return $null }
    return $dates[0]
}

function Get-IdentifierSortKey {
    param([string]$Identifier)
    if ($Identifier -match '^iPhone(?<major>\d+),(?<minor>\d+)$') {
        return '{0:D5}.{1:D5}' -f [int]$Matches.major, [int]$Matches.minor
    }
    return $Identifier
}

function Get-DarwinVersion {
    param([string]$IOSVersion)
    $parts = $IOSVersion.Split('.')
    $major = [int]$parts[0]
    $minor = if ($parts.Count -gt 1) { [Math]::Min([int]$parts[1], 6) } else { 0 }
    $darwinMajor = if ($major -ge 26) { $major - 1 } else { $major + 6 }
    return "$darwinMajor.$minor.0"
}

$firmwaresByDevice = @{}
$seenFirmwareByDevice = @{}
foreach ($firmware in $sourceFirmwares) {
    $version = [string]$firmware.version
    $build = [string]$firmware.build
    if ($firmware.beta -eq $true -or $firmware.rc -eq $true -or
        $version -notmatch '^\d+\.\d+(?:\.\d+)?$' -or -not $build) { continue }
    foreach ($identifier in @(ConvertTo-StringArray $firmware.deviceMap | Where-Object { $_ -match '^iPhone\d+,\d+$' })) {
        if (-not $firmwaresByDevice.ContainsKey($identifier)) {
            $firmwaresByDevice[$identifier] = [System.Collections.ArrayList]::new()
            $seenFirmwareByDevice[$identifier] = @{}
        }
        $key = "$version|$build"
        if ($seenFirmwareByDevice[$identifier].ContainsKey($key)) { continue }
        $seenFirmwareByDevice[$identifier][$key] = $true
        [void]$firmwaresByDevice[$identifier].Add([pscustomobject][ordered]@{
            version = $version
            build = $build
            darwin = Get-DarwinVersion $version
        })
    }
}

$devices = foreach ($device in $sourceDevices) {
    if ($device.type -ne 'iPhone') { continue }

    $identifiers = @(ConvertTo-StringArray $device.identifier | Where-Object { $_ -match '^iPhone\d+,\d+$' })
    foreach ($identifier in $identifiers) {
        $firmwares = if ($firmwaresByDevice.ContainsKey($identifier)) {
            @($firmwaresByDevice[$identifier] | Sort-Object `
                @{ Expression = { [version]$_.version } }, `
                @{ Expression = { $_.build } })
        } else { @() }
        $firmwares = [object[]]$firmwares
        [pscustomobject][ordered]@{
            identifier = $identifier
            name = ([string]$device.name -replace ' \((?:CDMA|GSM)\)$', '')
            boards = @(ConvertTo-StringArray $device.board | Sort-Object -Unique)
            models = @(ConvertTo-StringArray $device.model | Sort-Object -Unique)
            released = Get-EarliestDate $device.released
            firmwares = $firmwares
        }
    }
}

$devices = @($devices | Sort-Object @{ Expression = { Get-IdentifierSortKey $_.identifier } })
$catalog = [pscustomobject][ordered]@{
    schemaVersion = 1
    source = $appleDBRepository
    devices = $devices
}

$outputDirectory = Split-Path -Parent $OutputPath
if ($outputDirectory) {
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}
$json = ($catalog | ConvertTo-Json -Depth 6) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText($OutputPath, $json + "`n", [System.Text.UTF8Encoding]::new($false))
Write-Output "Wrote $($devices.Count) iPhone records to $OutputPath"

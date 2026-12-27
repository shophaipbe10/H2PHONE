param([switch]$DebugBuild)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (-not $env:CARGO_TARGET_DIR) { $env:CARGO_TARGET_DIR = Join-Path $PSScriptRoot 'target' }
    $labProfile = if ($DebugBuild) { 'debug' } else { 'release' }
    $labArguments = @('build', '--locked', '--manifest-path', (Join-Path $PSScriptRoot 'Cargo.toml'))
    if (-not $DebugBuild) { $labArguments += '--release' }
    & cargo @labArguments
    if ($LASTEXITCODE -ne 0) { throw 'Rust build failed' }
    $labOutput = Join-Path $PSScriptRoot 'dist'
    New-Item -ItemType Directory -Force -Path $labOutput | Out-Null
    $labBuiltExe = Join-Path $env:CARGO_TARGET_DIR "$labProfile/H2RealtimeLab.exe"
    $labDigest = (Get-FileHash -LiteralPath $labBuiltExe -Algorithm SHA256).Hash.ToLowerInvariant()
    $labFileName = 'H2RealtimeLab-' + $labDigest.Substring(0,12) + '.exe'
    $labPublishedExe = Join-Path $labOutput $labFileName
    # Versioned names allow rebuilding while an earlier lab window remains open.
    if (-not (Test-Path -LiteralPath $labPublishedExe)) {
        Copy-Item -LiteralPath $labBuiltExe -Destination $labPublishedExe
    }
    Set-Content -LiteralPath (Join-Path $labOutput 'current-exe.txt') -Value $labFileName -Encoding Ascii
    & (Join-Path $PSScriptRoot 'collect-notices.ps1') -OutputDirectory $labOutput
    Write-Host "EXE: $labPublishedExe"
} finally { Pop-Location }

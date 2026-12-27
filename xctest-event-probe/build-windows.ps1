$ErrorActionPreference = 'Stop'
if (-not $env:CARGO_TARGET_DIR) { $env:CARGO_TARGET_DIR = Join-Path $PSScriptRoot 'host/target' }
& cargo build --locked --release --manifest-path (Join-Path $PSScriptRoot 'host/Cargo.toml')
if ($LASTEXITCODE -ne 0) { throw 'XCTest probe host build failed' }
$probeDist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $probeDist | Out-Null
$probeBuilt = Join-Path $env:CARGO_TARGET_DIR 'release/H2EventProbeHost.exe'
$probeHash = (Get-FileHash -LiteralPath $probeBuilt -Algorithm SHA256).Hash.ToLowerInvariant()
$probeName = 'H2EventProbeHost-' + $probeHash.Substring(0,12) + '.exe'
if (-not (Test-Path -LiteralPath (Join-Path $probeDist $probeName))) { Copy-Item -LiteralPath $probeBuilt -Destination (Join-Path $probeDist $probeName) }
Set-Content -LiteralPath (Join-Path $probeDist 'current-host.txt') -Value $probeName -Encoding Ascii
Write-Host "Built $probeDist/$probeName; no phone launched or tested."

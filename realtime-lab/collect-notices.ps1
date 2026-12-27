param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$labMetadataText = & cargo metadata --locked --format-version 1 --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml')
if ($LASTEXITCODE -ne 0) { throw 'Could not resolve dependency notices' }
$labMetadata = ($labMetadataText -join "`n") | ConvertFrom-Json
$labNotices = Join-Path $OutputDirectory 'licenses'
New-Item -ItemType Directory -Force -Path $labNotices | Out-Null
$labSummary = @()
foreach ($labPackage in $labMetadata.packages) {
    $labSummary += [ordered]@{ name=$labPackage.name; version=$labPackage.version; license=$labPackage.license; source=$labPackage.source; repository=$labPackage.repository }
    $labPackageDirectory = Split-Path -Parent $labPackage.manifest_path
    $labFiles = @(Get-ChildItem -LiteralPath $labPackageDirectory -File | Where-Object { $_.Name -match '^(LICENSE|LICENCE|COPYING|COPYRIGHT|NOTICE)' })
    if ($labPackage.license_file) {
        $labExplicit = Join-Path $labPackageDirectory $labPackage.license_file
        if (Test-Path -LiteralPath $labExplicit -PathType Leaf) { $labFiles += Get-Item -LiteralPath $labExplicit }
    }
    if (-not $labFiles.Count -and $labPackage.source -like 'git+*') {
        $labFiles = @(Get-ChildItem -LiteralPath (Split-Path -Parent $labPackageDirectory) -File | Where-Object { $_.Name -match '^(LICENSE|LICENCE|COPYING|COPYRIGHT|NOTICE)' })
    }
    if ($labFiles.Count) {
        $labDestination = Join-Path $labNotices ($labPackage.name + '-' + $labPackage.version)
        New-Item -ItemType Directory -Force -Path $labDestination | Out-Null
        foreach ($labFile in $labFiles) { Copy-Item -LiteralPath $labFile.FullName -Destination $labDestination -Force }
    }
}
$labSummary | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $labNotices 'dependencies.json') -Encoding UTF8
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE') -Destination (Join-Path $OutputDirectory 'LICENSE') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD_PARTY_NOTICES.md') -Destination $OutputDirectory -Force

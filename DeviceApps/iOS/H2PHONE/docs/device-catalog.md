# Device catalog

H2 bundles a compact iPhone hardware catalog at
`H2/Resources/DeviceCatalog.json`. The data is derived from
[AppleDB](https://github.com/littlebyteorg/appledb) and is available under the
MIT license copied to `H2/Resources/AppleDB-LICENSE.txt`.

## Refreshing the catalog

From the repository root on Windows, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Scripts/generate-device-catalog.ps1
```

The generator downloads AppleDB's static `/device/main.json` endpoint, keeps
valid iPhone identifiers, attaches stable firmware/build compatibility from
AppleDB's iOS catalog, normalizes GSM/CDMA marketing-name suffixes, and writes
a deterministic catalog sorted by hardware identifier. It does not run
during an app build, so releases always use the reviewed file in the repository.

For an offline or reproducible refresh, pass `-SourcePath` with a downloaded
AppleDB JSON file. `-OutputPath` can be used to inspect the generated result
without replacing the bundled catalog.

The Swift loader rejects unsupported schema versions and returns an empty
catalog when the resource is missing or malformed, allowing callers to retain
their existing fallback behavior.

`DeviceProfileGenerationService` only emits models with reviewed RAM, CPU, storage,
and screen specifications. A model/iOS range with no fully verified tuple
fails without changing the active config; it never fills missing hardware
with guessed values.

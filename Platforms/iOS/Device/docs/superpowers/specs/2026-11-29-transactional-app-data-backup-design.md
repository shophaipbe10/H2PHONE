# Transactional App Data Backup and Clean Design

## Intent

Implement real app-data backup and cleanup for apps whose `Backup & Clear` toggle is enabled when the user runs Change. The operation creates a verified snapshot of persistent app data, clears that app's old data so the new fake profile starts clean, and never modifies apps that were not explicitly selected for backup and cleanup.

## User-visible behavior

- `Fake Info` and `Backup & Clear` remain independent toggles.
- An app with only `Fake Info` enabled receives the new fake profile and keeps all existing data.
- An app with `Backup & Clear` enabled is terminated, backed up, verified, and cleared during Change.
- Change shows phase-aware progress: preparing, closing apps, backing up, verifying, cleaning, and activating the profile.
- The whole Change transaction is all-or-nothing. If any selected app cannot be backed up or verified, no selected app is cleared and the profile is not changed.
- If cleanup fails after one or more apps were cleared, H2PHONE restores every already-cleared app from the verified staging snapshots and does not change the profile.
- The result profile records the verified backup manifest for each affected bundle ID.

## Data scope

Backup and cleanup apply only to the application's main data container.

Included:

- `Documents`
- Persistent `Library` content, including preferences and application support
- Other persistent files at the main container root that are owned by the app

Excluded:

- The installed `.app` bundle, executable, and IPA
- `Library/Caches`
- `tmp`
- `.com.apple.mobile_container_manager.metadata.plist` and other container-manager metadata
- App Groups and shared containers
- Keychain
- iCloud and remote data

Restore requires the application to be installed with the same bundle ID. Container metadata is always preserved from the current installation.

## Storage layout

Use `/var/mobile/Library/Application Support/H2PHONE/Backups` as the logical storage root.

Each Change creates a transaction directory:

```text
Backups/
  <profile-uuid>/
    manifest.plist
    apps/
      <filesystem-safe-bundle-id>/
        manifest.plist
        payload/
```

Work is first written below a sibling staging directory named with a fresh transaction UUID. A completed backup is promoted only after every selected app passes verification. Incomplete staging directories are never presented as restorable backups and are removed on the next safe startup.

## Manifest and verification

The profile manifest records:

- schema version
- profile UUID and creation date
- source profile name
- selected bundle IDs
- per-app status, relative snapshot path, file count, byte count, and verification timestamp

Each per-app manifest records every copied regular file's relative path, byte length, and SHA-256 digest. Directories and symbolic links are recorded by type; symbolic links are copied as links and must resolve within the source container. Links escaping the container cause the transaction to fail.

Absolute symbolic links are rejected even when they currently resolve inside the source container, because reinstalling an app can change its container UUID. Relative links are accepted only when their normalized destination remains inside the source container.

Snapshots preserve POSIX mode, ownership, creation/modification timestamps, extended attributes, ACLs, and iOS file-protection metadata. Restore verifies this metadata as well as file contents; a copier that cannot preserve it must fail rather than produce an unusable snapshot.

Verification re-enumerates the staging payload, rejects unexpected entries, and checks file count, total bytes, and every SHA-256 digest. Cleanup cannot start until every selected app has a verified manifest.

## Native architecture

Add a native Objective-C service exposed to Swift through the existing bridging header.

Responsibilities:

- Resolve each installed app's main data container via LaunchServices runtime APIs.
- Dynamically request app termination through available FrontBoard/LaunchServices runtime APIs without adding a hard private-framework link.
- Terminate the main app plus associated extensions/background processes that can write to the same container, then confirm no related process remains active before copying or clearing data; timeout is an error.
- Preflight source readability, destination writability, and available disk capacity before copying.
- Copy persistent data without following unsafe symbolic links.
- Generate and verify manifests.
- Clear only included source paths while preserving excluded paths and container metadata.
- Restore already-cleared apps from staging if a later cleanup step fails.
- Return structured phase/progress and error information to Swift.

The native API accepts an ordered list of bundle IDs and a profile UUID. It returns verified app backup records only after the transaction commits. No shell commands or external archive tools are used.

## Swift integration

`InstalledAppDeviceService.change` performs operations in this order:

1. Generate the coherent random device profile in memory.
2. Collect apps with `backupData == true`.
3. Run the native transactional backup and cleanup for those bundle IDs.
4. Activate the generated fake profile only after the native transaction commits.
5. Store returned verified manifests in `DeviceProfile.backedUpApps`.

If fake-profile activation fails after cleanup committed, the service requests rollback of the just-created transaction before reporting failure. The newly created backup must not be treated as an active profile snapshot unless both cleanup and profile activation succeed.

Progress is published to `H2Store.operation` and rendered by the existing Change loading overlay. Repeated Change submissions remain disabled while the transaction runs.

## Safety invariants

- No toggle, no filesystem operation for that bundle ID.
- No verified backup, no cleanup.
- One app failure aborts the whole transaction.
- A partial cleanup triggers restoration before returning an error.
- Never delete the container root.
- Never delete or overwrite container-manager metadata.
- Never follow a path outside the resolved source container or transaction directory.
- Never use bundle IDs directly as unchecked filesystem paths.
- Never report backup, cleanup, activation, or rollback success before verification.
- Existing backups are immutable; a new Change creates a new profile UUID directory.

## Crash recovery journal

The transaction maintains a durable journal written atomically before every irreversible phase. It records the transaction UUID, selected apps, verified staging locations, promoted backup location, per-app cleanup status, and whether profile activation committed.

On H2PHONE startup, an unfinished transaction blocks Change and other destructive operations. H2PHONE automatically restores every app whose cleanup status reached started or completed, verifies the restored data, and only then marks the transaction recovered. A reboot or process death is therefore handled like an ordinary cleanup error. If recovery fails, staging and journal evidence remain, the UI shows recovery-required status, and no further Change is allowed.

## Backup security

Backup directories and manifests use owner-only filesystem permissions and the strongest iOS file-protection class compatible with foreground operation. The first release does not add a user password or a separate encryption key stored on the same jailbroken device. Manifests never include file contents, tokens, or database values in logs or UI errors.

## Retention and deletion

A backup remains immutable for as long as its profile exists. There is no automatic pruning of backups belonging to existing profiles. Deleting a non-active profile presents explicit confirmation that its associated app-data backup will also be permanently removed. Successful profile deletion removes the backup directory and manifest. If backup deletion fails, the profile remains visible and the operation reports an error instead of silently orphaning sensitive data.

## Permissions and compatibility

- Support iOS 16+ on both rootless and roothide packages.
- Keep RootHide AppDataContainers entitlements and validate that the standard rootless platform/no-container entitlements can resolve and access selected user-app containers.
- Safari remains selectable for Fake Info, but backup and cleanup must reject system apps in the first release. Only installed user applications are eligible for destructive data operations.
- H2PHONE itself and H2DEV are never eligible for cleanup.

## Failure handling

Errors identify the phase and bundle ID without exposing private file contents. Expected failures include insufficient disk space, container lookup failure, app termination timeout, permission denial, unsafe symlink, copy failure, verification mismatch, cleanup failure, rollback failure, and profile activation failure.

If automatic rollback fails, the operation stops, preserves staging and manifest evidence, marks the transaction as recovery-required, and presents a high-priority error. It must not retry cleanup or activate the new profile.

## UI changes

- Enable the `Backup & Clear` toggle only for eligible user apps.
- Replace “not available” copy with a concise explanation that Change backs up persistent data and then clears it.
- Change confirmation lists the number of apps to be backed up and cleaned.
- Loading text reflects the current native phase.
- Profile history displays backup data count and bytes from verified manifests only.
- Rollback execution remains a separate follow-up unless included in an explicitly approved implementation plan; this project guarantees recovery of the current Change transaction, not arbitrary historical restore UI.

## Approaches considered

- Selected: raw directory snapshots with manifests. This is fastest, dependency-free, straightforward to verify, and supports transactional recovery. It uses more disk space than compression.
- Rejected: per-app ZIP archives. They save space but increase Change latency and complicate verification and partial-failure recovery.
- Rejected: external `tar` or other shell tools. They introduce rootless/roothide path and dependency differences and weaken structured error handling.

## Testing strategy

- Pure manifest/path-policy tests cover included/excluded paths, traversal rejection, filesystem-safe bundle IDs, symlink containment, and verification mismatches.
- File-operation integration tests use temporary synthetic containers and inject failures at copy, verification, cleanup, and rollback phases.
- Service tests prove that profile activation happens only after committed cleanup and that activation failure invokes transaction rollback.
- Source/package checks verify bridge exposure, Theos compilation inputs, and required entitlements.
- Device validation is required on both rootless and roothide before enabling the destructive toggle in a release build.

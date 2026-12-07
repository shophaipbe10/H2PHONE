# Change Profile and app-data backup status

Last updated: 2026-12-04

## Current status

Change Profile, profile restore, and selected-app **Backup & Clear** are implemented in the jailbreak build. The SwiftUI preview/non-Theos build intentionally reports the device service as unavailable.

`Fake Info` and `Backup & Clear` are independent per-app options:

- `Fake Info` controls whether the selected generated profile is exposed to that app.
- `Backup & Clear` controls whether the app's persistent data is snapshotted and cleaned when leaving the current profile.
- Only eligible installed user applications can enable destructive backup/cleanup. H2, legacy DEV bundle IDs, Safari, system apps, and invalid bundle identifiers are excluded.

## Change Profile flow

`ProfileChangeService` currently performs this transaction:

1. Generate a coherent device profile in memory.
2. Collect enabled Fake Info bundle IDs.
3. Collect eligible apps with `Backup & Clear` enabled.
4. Create a staging backup ID.
5. Terminate selected apps and wait for them to become quiescent.
6. Copy and verify their persistent data, then clean the included live data.
7. Activate the generated profile only after backup and cleanup succeed.
8. Mark the staging transaction as activated.
9. Promote the staging snapshot into the profile slot being left.
10. Add the newly generated profile to history and make it active.

If any step fails, the service attempts to restore the staging app data and reactivate the previous profile before returning the error.

## Restore Profile flow

When restoring a previous profile:

1. Optionally back up and clean the currently active profile's selected apps.
2. Activate the target generated profile, or restore original device values for the Original profile.
3. If the target profile has a saved app-data slot, restore that data before apps are launched again.
4. Finish and promote the snapshot of the profile being left.
5. Update the active profile in history.

Deleting a non-active profile first deletes its associated backup. If backup deletion fails, the profile remains visible.

## Backup data scope

New snapshots include persistent entries from:

- the app's main data container; and
- App Group containers resolved for that app.

The following are excluded:

- `tmp`;
- `Library/Caches`;
- container-manager metadata beginning with `.com.apple.mobile_container_manager.`;
- the installed application bundle and executable; and
- Keychain, iCloud, remote server state, and other data outside the resolved containers.

New lightweight snapshots do not add extension containers. Restore can still read legacy snapshots that contain `extensionIDs`.

## Verification and path safety

- Bundle IDs and profile IDs are validated before being used as path components.
- Backup traversal resolves parent paths and rejects entries outside the selected container.
- Included regular files are inventoried with byte counts and SHA-256 hashes.
- Symlinks are recorded and verified; unsafe paths cause the operation to fail.
- Main-container and App Group payloads are verified before cleanup and again before restore.
- The container root is preserved; only included content is cleaned.
- App termination has a 30-second quiescence timeout.

## Storage and transaction journal

The current implementation stores snapshots below the H2 app container:

```text
Documents/AppDataBackups/<profile-or-staging-id>/
```

Each app snapshot contains a payload and manifest. A transaction-level `journal.plist` records states such as cleanup started, cleaned, and activated.

At application startup, `H2AppDelegate` calls `recoverIfNeeded`. Any snapshot with an unfinished journal is rolled back before normal destructive work continues. Staging snapshots are promoted into stable profile slots only after activation succeeds.

## Profile history

- SwiftUI history is persisted through `ProfileHistoryService`.
- Each `DeviceProfile` stores its generated profile, enabled app IDs, and verified backup summary.
- Backup summaries shown in history are derived from native backup records.
- Backup-selection preferences are persisted separately through `TargetAppPreferencesService`.

## Progress and errors

Native progress messages are relayed to `H2Store.operation`, so Change/Restore UI can show phases such as closing apps, backing up, cleaning, activating, restoring, and finishing.

Errors are returned with a phase-specific message and also appended to the H2 diagnostic log. Logs should describe paths and states without intentionally dumping file contents.

## Important files

- `UI/Core/H2Store.swift`: UI state, history updates, Change/Restore entry points.
- `UI/Services/Device/DeviceService.swift`: UI-facing device-service contract.
- `UI/Services/Device/InstalledAppService.swift`: installed-app discovery, Fake Info updates, and operation delegation.
- `UI/Services/Profile/ProfileChangeService.swift`: Change workflow.
- `UI/Services/Profile/ProfileRestoreService.swift`: Restore workflow.
- `UI/Services/Profile/ProfileBackupTransaction.swift`: shared staging, finish, promotion, and rollback behavior.
- `UI/Services/Profile/ProfileHistoryService.swift`: profile-history persistence.
- `UI/Services/TargetApp/PreferencesService.swift`: per-app Backup & Clear selection persistence.
- `UI/Features/TargetAppViews.swift`: Fake Info and Backup & Clear UI.
- `App/H2AppDataBackupService.m`: copy, hash verification, cleanup, restore, slot promotion, deletion, and recovery.
- `App/H2AppContainerResolver.m`: main, App Group, and legacy extension container lookup.
- `App/H2AppProcessController.m`: app termination and writer-quiescence checks.
- `App/H2ProfileActivationService.m`: generated-profile activation and Original restoration.
- `App/H2AppDataBackupTypes.m`: eligibility and safe-path policy.

## Known limits and follow-up checks

- Backups are raw directory snapshots, not compressed archives.
- Backups are not separately encrypted with a user password; protection depends on the device and app-container filesystem protections.
- Keychain, App Attest, APNs tokens, iCloud data, and server-side account state are not restored by app-data snapshots.
- The actual storage root is currently inside H2's Documents directory, not the older design path under `/var/mobile/Library/Application Support`.
- App Group support exists in the current code even though the older design document described main-container-only scope.
- Destructive backup/restore behavior should be revalidated on both ordinary rootless and RootHide after changes to entitlements, container resolution, or process termination.
- Do not treat the older design specifications as exact runtime documentation; this file records the current implemented behavior.

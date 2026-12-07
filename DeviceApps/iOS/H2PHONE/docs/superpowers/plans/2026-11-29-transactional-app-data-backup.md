# Transactional App Data Backup Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Back up and verify persistent data for explicitly selected user apps, clear that data transactionally during Change, and recover automatically from failures or process death.

**Architecture:** A native Objective-C backup subsystem owns container resolution, process termination, filesystem snapshots, manifests, journals, cleanup, and rollback. Swift invokes one transaction before fake-profile activation and publishes progress into the existing loading UI. Every destructive transition is journaled and no cleanup occurs until all selected snapshots verify.

**Tech Stack:** Objective-C ARC, Foundation/UIKit runtime APIs, CommonCrypto SHA-256, Swift 5/SwiftUI, Theos, PowerShell source guards

**Spec:** `docs/superpowers/specs/2026-11-29-transactional-app-data-backup-design.md`

## Global Constraints

- iOS 16+; support both rootless and roothide packages.
- Operate only on explicitly selected installed user-app main data containers.
- Never touch `.app`, App Groups, Keychain, iCloud, system apps, H2PHONE, or H2DEV.
- Exclude `Library/Caches`, `tmp`, and container-manager metadata.
- No verified backup means no cleanup; one failure aborts the whole Change.
- Never delete a container root or follow a path outside the source/transaction root.
- Journal every irreversible transition atomically and recover unfinished cleanup before another Change.
- Do not enable destructive UI for a package scheme until its on-device access and recovery checklist passes.

## Review Focus

- An app reinstall changes its container UUID between backup and restore; restore must target the newly resolved container while preserving its current metadata.
- The device runs out of space after preflight but during the final app copy; no cleanup may start and staging remains non-restorable.
- H2PHONE is killed after journaled cleanup starts but before the per-app completed marker; startup recovery must restore that app idempotently.
- An extension keeps writing after the main app exits; termination verification must fail before snapshotting.
- Deleting a profile whose backup directory cannot be removed must keep the profile visible and report failure.

---

### Task 1: Backup contracts, eligibility, and safe paths

**Files:**
- Create: `H2PHONE/H2AppDataBackupTypes.h`
- Create: `H2PHONE/H2AppDataBackupTypes.m`
- Modify: `H2PHONE/H2InstalledAppService.m`
- Modify: `H2PHONE/Makefile`
- Test: `Tests/SourceTests.ps1`

**Interfaces:**
- Produces: `H2BackupPhase`, `H2BackupErrorDomain`, `H2BackupSafeComponent(NSString *)`, `H2BackupShouldIncludeRelativePath(NSString *)`, and installed-app record key `backupEligible`.
- Consumes: installed application bundle ID and `applicationType` from the existing LaunchServices discovery.

- [ ] **Step 1: Add failing guards for eligibility and path policy**

Assert that only `applicationType == "User"` apps excluding H2PHONE/H2DEV can be backup eligible; safe components cannot contain separators or traversal; caches, tmp, and metadata are excluded.

- [ ] **Step 2: Run the focused source test and verify RED**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/SourceTests.ps1`

Expected: FAIL because the policy types and `backupEligible` record do not exist.

- [ ] **Step 3: Implement the contracts and pure policy functions**

Keep path policy independent of private APIs so all later filesystem code consumes one inclusion decision.

- [ ] **Step 4: Run the source suite and verify GREEN**

- [ ] **Step 5: Commit**

Commit message: `feat: define app data backup policy`

### Task 2: Container resolution and process quiescence

**Files:**
- Create: `H2PHONE/H2AppContainerResolver.h`
- Create: `H2PHONE/H2AppContainerResolver.m`
- Create: `H2PHONE/H2AppProcessController.h`
- Create: `H2PHONE/H2AppProcessController.m`
- Modify: `H2PHONE/Makefile`
- Test: `Tests/SourceTests.ps1`

**Interfaces:**
- Consumes: backup-eligible bundle IDs from Task 1.
- Produces: `-dataContainerURLForBundleID:error:` and `-terminateAndWaitForBundleID:timeout:error:`; resolver returns a standardized URL whose resolved path is validated under Mobile Containers Data/Application.

- [ ] **Step 1: Add failing tests for resolver and termination contracts**

Cover missing proxy/container, system bundle rejection, canonical container-root validation, dynamic FrontBoard loading, extension/background-process enumeration, and timeout errors.

- [ ] **Step 2: Run the focused test and verify RED**

- [ ] **Step 3: Implement read-only resolution and termination verification**

Use runtime selectors/dlopen so the package does not hard-link private frameworks. Termination success requires no process associated with the bundle or its extensions to remain active.

- [ ] **Step 4: Run the source suite and verify GREEN**

- [ ] **Step 5: Commit**

Commit message: `feat: resolve and quiesce app containers`

### Task 3: Snapshot copier, metadata, and manifest verification

**Files:**
- Create: `H2PHONE/H2AppDataSnapshotter.h`
- Create: `H2PHONE/H2AppDataSnapshotter.m`
- Modify: `H2PHONE/Makefile`
- Test: `Tests/SourceTests.ps1`

**Interfaces:**
- Consumes: canonical source/destination URLs and path policy from Task 1.
- Produces: `-snapshotContainerURL:toPayloadURL:manifestURL:error:` and `-verifyPayloadURL:manifestURL:error:` returning file count and byte count.

- [ ] **Step 1: Add failing guards for copy and verification invariants**

Cover SHA-256 per regular file, relative symlink containment, absolute-link rejection, unexpected-file rejection, count/byte/digest mismatch, metadata/xattr preservation, and owner-only/file-protection attributes.

- [ ] **Step 2: Run the focused test and verify RED**

- [ ] **Step 3: Implement snapshot and verification**

Enumerate without following links, copy to a fresh payload, preserve required metadata, atomically write a binary-plist manifest, then independently re-enumerate and hash the payload.

- [ ] **Step 4: Run the source suite and verify GREEN**

- [ ] **Step 5: Commit**

Commit message: `feat: snapshot and verify app data`

### Task 4: Durable transaction, cleanup, and crash recovery

**Files:**
- Create: `H2PHONE/H2AppDataTransaction.h`
- Create: `H2PHONE/H2AppDataTransaction.m`
- Modify: `H2PHONE/Makefile`
- Test: `Tests/SourceTests.ps1`

**Interfaces:**
- Consumes: resolver/controller from Task 2 and snapshotter from Task 3.
- Produces: `-prepareBundleIDs:profileID:progress:error:`, `-commitCleanupWithProgress:error:`, `-rollbackWithProgress:error:`, and `+recoverInterruptedTransactionWithProgress:error:`.

- [ ] **Step 1: Add failing transaction-state assertions**

Pin the ordered states `preparing → backingUp → verified → cleanupStarted → cleanupCompleted → profileActivated`, atomic journal writes before each destructive step, disk-space preflight, rollback of every started app, and startup recovery blocking new transactions.

- [ ] **Step 2: Run the focused test and verify RED**

- [ ] **Step 3: Implement prepare and verified promotion**

Resolve and quiesce every app, preflight capacity with margin, create/verify all staging snapshots, then atomically promote the transaction without cleaning data.

- [ ] **Step 4: Implement cleanup and idempotent rollback**

Delete only included children, preserve container root/exclusions, journal `cleanupStarted` before deletion, and restore into the newly resolved current container during rollback.

- [ ] **Step 5: Implement startup recovery**

Recover any non-activated transaction before exposing destructive operations; retain evidence and return recovery-required on rollback failure.

- [ ] **Step 6: Run the source suite and verify GREEN**

- [ ] **Step 7: Commit**

Commit message: `feat: add transactional app data cleanup`

### Task 5: Native facade and Swift Change integration

**Files:**
- Create: `H2PHONE/H2AppDataBackupService.h`
- Create: `H2PHONE/H2AppDataBackupService.m`
- Modify: `H2PHONE/H2PHONE-Bridging-Header.h`
- Modify: `H2PHONE/H2PhoneAppDelegate.m`
- Modify: `H2PHONE/Makefile`
- Modify: `H2PhoneSwiftUI/Models/H2Models.swift`
- Modify: `H2PhoneSwiftUI/Services/DeviceService.swift`
- Modify: `H2PhoneSwiftUI/Core/H2Store.swift`
- Test: `Tests/SourceTests.ps1`

**Interfaces:**
- Consumes: `H2AppDataTransaction` from Task 4 and generated profile activation.
- Produces: Objective-C facade methods `performBackupAndCleanForBundleIDs:profileID:progress:error:`, `rollbackProfileID:error:`, `recoverIfNeededWithProgress:error:`, and `deleteBackupForProfileID:error:`; Swift `ProfileAppBackup` gains verified relative snapshot metadata.

- [ ] **Step 1: Add failing service-order assertions**

Assert backup selection uses only `backupData`, native commit completes before `activateProfile`, activation failure invokes transaction rollback, and `backedUpApps` comes only from verified native records.

- [ ] **Step 2: Run the focused test and verify RED**

- [ ] **Step 3: Implement the native facade and bridge exposure**

Map native phases/errors to stable dictionaries/blocks and invoke startup recovery from the app delegate before enabling Change.

- [ ] **Step 4: Integrate Change ordering and progress**

Generate the profile, run backup/clean, activate fake info, mark the transaction activated, and publish phase-aware `OperationState.loading` messages.

- [ ] **Step 5: Run the source suite and verify GREEN**

- [ ] **Step 6: Commit**

Commit message: `feat: integrate backup cleanup with Change`

### Task 6: Enable eligible UI and transactional profile deletion

**Files:**
- Modify: `H2PhoneSwiftUI/Models/H2Models.swift`
- Modify: `H2PhoneSwiftUI/Services/DeviceService.swift`
- Modify: `H2PhoneSwiftUI/Core/H2Store.swift`
- Modify: `H2PhoneSwiftUI/Features/TargetAppsAndOperationsViews.swift`
- Modify: `H2PhoneSwiftUI/Features/DashboardAndProfilesViews.swift`
- Test: `Tests/SourceTests.ps1`

**Interfaces:**
- Consumes: `backupEligible` discovery and backup facade from Task 5.
- Produces: enabled backup toggle for eligible user apps, phase-aware confirmation copy, and async `deleteProfile` that removes backup first and model state second.

- [ ] **Step 1: Add failing UI/state assertions**

Cover ineligible disabled toggle, selected count, no filesystem action for untoggled apps, verified byte/count display, destructive profile deletion confirmation, and keeping the profile when native backup deletion fails.

- [ ] **Step 2: Run the focused test and verify RED**

- [ ] **Step 3: Implement UI and deletion flow**

Keep Fake Info independent, explain backup-then-clean accurately, bind progress to the existing loading overlay, and await backup deletion before removing a profile.

- [ ] **Step 4: Run the source suite and verify GREEN**

- [ ] **Step 5: Commit**

Commit message: `feat: enable app data backup workflow`

### Task 7: Package guards, recovery documentation, and device gate

**Files:**
- Modify: `Tests/SourceTests.ps1`
- Modify: `docs/build-install.md`
- Create: `docs/app-data-backup.md`
- Modify: `control`

**Interfaces:**
- Consumes: all prior tasks.
- Produces: operator recovery documentation and release checklist for rootless/roothide device validation.

- [ ] **Step 1: Add package/source guards**

Assert every new native file is compiled, bridge declarations exist, RootHide retains AppDataContainers access, rootless retains platform/no-container access, destructive eligibility excludes system/internal apps, and startup recovery precedes Change availability.

- [ ] **Step 2: Document storage, retention, recovery-required handling, and manual device matrix**

The matrix covers backup/clear success, insufficient space, forced kill during each cleanup boundary, activation rollback, app reinstall/container UUID change, profile deletion failure, small and large datasets, and both package schemes.

- [ ] **Step 3: Run repository verification without producing a release artifact**

Run: source, structure, catalog, web fingerprint, and `git diff --check` suites. Do not run package builds unless the user separately requests them.

- [ ] **Step 4: Keep destructive release gated**

Do not tag a release that enables backup cleanup until the device matrix passes on rootless and roothide. Record results in `docs/app-data-backup.md`.

- [ ] **Step 5: Commit**

Commit message: `docs: add app data backup recovery guide`

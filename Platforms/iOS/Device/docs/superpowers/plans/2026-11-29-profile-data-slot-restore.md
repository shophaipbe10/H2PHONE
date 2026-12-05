# Profile Data Slot Restore Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Save selected app data into the profile being left and restore the selected historical profile's own data and fake configuration transactionally.

**Architecture:** Native backup operations first write a unique staging transaction, then atomically promote it into the departed profile's stable data slot only after the destination profile activates. Swift profiles retain their generated activation payload and enabled app IDs. Restore stages the current profile, restores the target slot, activates the target, and rolls back the staging transaction on failure.

**Tech Stack:** Objective-C ARC/Foundation, Swift concurrency/SwiftUI, Theos source guards

**Spec:** User-approved profile-slot semantics in conversation on 2026-11-29.

## Global Constraints

- Only apps currently selected for Backup & Clean are backed up, cleaned, or restored.
- Never overwrite a stable profile slot before the replacement staging snapshot is verified and the target profile activates.
- Apps not selected for backup remain untouched.
- Restore failure must return app data and fake configuration to the profile being left.

## Review Focus

- Repeatedly leaving the same profile replaces its slot without losing the previous slot on promotion failure.
- A target with no saved slot starts clean after current selected apps are backed up and cleaned.
- Original profile activation disables fake runtime configuration.
- Activation failure after target restore recovers current data and current fake configuration.
- Profile UI updates the departed profile's manifest only after native success.

---

### Task 1: Stable native profile slots

**Files:** `H2PHONE/H2AppDataBackupService.h`, `H2PHONE/H2AppDataBackupService.m`, `Tests/SourceTests.ps1`

- [ ] Add failing guards for slot existence and atomic staging promotion.
- [ ] Implement `hasBackupForProfileID` and `promoteBackupFromProfileID:toProfileID:error:` with recoverable destination replacement.
- [ ] Run source tests.

### Task 2: Profile activation state

**Files:** `H2PhoneSwiftUI/Models/H2Models.swift`, `H2PhoneSwiftUI/Models/GeneratedDeviceProfile.swift`, `H2PHONE/H2ProfileActivationService.*`, preview fixtures

- [ ] Add failing guards for generated payload, enabled IDs, and original restore.
- [ ] Store activation data in each runtime profile and expose native original activation.
- [ ] Run source tests.

### Task 3: Change and restore orchestration

**Files:** `H2PhoneSwiftUI/Services/DeviceService.swift`, `H2PhoneSwiftUI/Core/H2Store.swift`, `H2PhoneSwiftUI/Features/TargetAppsAndOperationsViews.swift`

- [ ] Add failing guards for staging-before-restore, target activation, failure rollback, and enabled UI.
- [ ] Change service interfaces to receive the active profile and selected apps.
- [ ] Save the departed slot, restore/activate the target, and update manifests only after success.
- [ ] Enable the rollback sheet with loading protection.
- [ ] Run source tests and diff checks.

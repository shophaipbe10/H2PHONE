# Profile Rollback Confirmation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the approved native-alert rollback confirmation.

**Architecture:** Replace `RollbackSheet` with an alert attached to `RootView`. Continue calling `store.restore(profile, backupCurrent: true)` and reuse the root loading/status presentation.

**Tech Stack:** SwiftUI, source assertions in PowerShell

**Spec:** `docs/superpowers/specs/2026-11-30-profile-rollback-sheet-design.md`

## Global Constraints

- iOS 16 compatible.
- No backend behavior changes.
- No custom sheet or scrolling content.

## Review Focus

- Long profile/model names must remain readable in the native alert message.
- Loading must block dismissal and duplicate submission.
- Restore failure must remain visible in the active sheet.
- Dynamic Type must not clip the primary action.

---

### Task 1: Native rollback alert

**Files:**
- Modify: `Tests/SourceTests.ps1`
- Modify: `H2PhoneSwiftUI/Features/DashboardAndProfilesViews.swift`
- Modify: `H2PhoneSwiftUI/Features/TargetAppsAndOperationsViews.swift`

**Interfaces:**
- Consumes: `H2Store.active`, `DeviceProfile`, and `H2Store.restore(_:backupCurrent:)`.
- Produces: native confirmation alert with unchanged restore behavior and removal of `RollbackSheet`.

- [ ] Update source assertions for the native alert and actions.
- [ ] Run source tests and confirm they fail against the old UI.
- [ ] Implement the approved SwiftUI alert and remove the custom sheet.
- [ ] Run source tests and `git diff --check`.

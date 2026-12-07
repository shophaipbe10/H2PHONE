# Lightweight Rollback Sheet Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the heavy rollback confirmation with a compact, modern, non-scrolling medium bottom sheet.

**Architecture:** Keep the existing `rollbackTarget` presentation flow and replace only `RollbackSheet`'s view hierarchy. Render a static profile summary and availability notice without backup rows, material footer, or restoration behavior changes.

**Tech Stack:** SwiftUI, PowerShell source regression tests

**Spec:** `docs/superpowers/specs/2026-11-29-lightweight-rollback-sheet-design.md`

## Global Constraints

- Support the existing iOS 16 minimum.
- Do not change profile storage, generation, Change, or tweak runtime behavior.
- Do not enable application-data restoration.
- Do not add dependencies.

## Review Focus

- Long profile names must truncate cleanly instead of expanding the sheet.
- The Original profile and generated profiles must use the same summary layout.
- The unavailable rollback action must remain clearly explained.
- Tapping Cancel must dismiss immediately.
- Profile history navigation and selection must remain unchanged.

---

### Task 1: Compact rollback confirmation

**Files:**
- Modify: `H2PhoneSwiftUI/Features/TargetAppsAndOperationsViews.swift`
- Modify: `H2PhoneSwiftUI/Features/DashboardAndProfilesViews.swift`
- Modify: `Tests/SourceTests.ps1`
- Modify: `control`

**Interfaces:**
- Consumes: `RollbackSheet(profile:)`, `RootView.rollbackTarget`, `DeviceProfile`
- Produces: the same `RollbackSheet(profile:)` interface with a lightweight body

- [ ] **Step 1: Write failing regression assertions**

Assert that `RollbackSheet` uses a compact static summary, contains no `ScrollView`, `ForEach(profile.backedUpApps)`, `safeAreaInset`, or `ultraThinMaterial`, and is presented with the medium detent.

- [ ] **Step 2: Run the focused test and verify RED**

Run: `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/SourceTests.ps1`

Expected: FAIL because the current rollback sheet contains the heavy hierarchy and uses `.large`.

- [ ] **Step 3: Implement the compact sheet**

Replace `RollbackSheet.body` with a static `VStack` containing a rollback icon, profile name, model/iOS/date summary, a concise unavailable warning, and Cancel plus disabled Roll Back buttons. Open at `.medium` and allow `.large` as an accessibility fallback.

- [ ] **Step 4: Run complete verification**

Run the source, structure, device catalog, and web fingerprint suites plus `git diff --check`; all must exit zero.

- [ ] **Step 5: Release only under the repository's existing push authorization**

Increment the package patch version, commit the scoped files and approved design/plan, push `develop`, and create a new non-existing annotated version tag. Report the Actions link once without polling.

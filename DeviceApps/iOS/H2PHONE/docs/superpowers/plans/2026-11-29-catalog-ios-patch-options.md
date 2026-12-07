# Catalog iOS Patch Options Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Populate iOS range options from real firmware versions bundled in DeviceCatalog and preserve saved selections across the v2-to-v3 catalog migration.

**Architecture:** `ProfileGenerationSettings` derives a semantically sorted unique version list from `DeviceCatalog.bundled`, with the existing v2 list as an offline fallback and migration source. `DeviceProfileGenerator` compares complete numeric version components so patch ranges select the intended firmware.

**Tech Stack:** Swift 5, Foundation, bundled AppleDB JSON, PowerShell source guards

**Spec:** Approved in conversation on 2026-11-29.

## Global Constraints

- Never invent firmware versions; options must come from the bundled catalog.
- Preserve existing saved model and iOS selections when migrating catalog version 2 to 3.
- Keep a deterministic fallback if the bundle catalog cannot load.

## Review Focus

- Semantic sorting must place `16.7.2` before `16.7.10`.
- Patch-level minimum and maximum bounds must not collapse to the same minor version.
- A v2 saved index must map by version string, not retain its old numeric index.
- Empty catalog loading must retain the reviewed fallback options.
- Duplicate firmware versions across devices must appear once.

---

### Task 1: Catalog-derived options and migration

**Files:**
- Modify: `H2PhoneSwiftUI/Models/ProfileGenerationSettings.swift`
- Modify: `Tests/SourceTests.ps1`

- [ ] Add failing guards for catalog derivation, uniqueness, semantic sorting, fallback, and catalog version 3 migration.
- [ ] Implement catalog-derived `iosOptions` and v2 string-based migration.
- [ ] Run source tests and confirm green.

### Task 2: Patch-aware profile generation

**Files:**
- Modify: `H2PhoneSwiftUI/Services/DeviceProfileGenerator.swift`
- Modify: `Tests/SourceTests.ps1`

- [ ] Add failing guards for full component parsing and lexicographic comparison.
- [ ] Replace major/minor tuple comparison with complete numeric component comparison.
- [ ] Run source tests and `git diff --check`.

### Task 3: Release

- [ ] Increment `control` version.
- [ ] Commit scoped changes, push `develop`, create and push a new tag.
- [ ] Report the Actions workflow link once without polling.

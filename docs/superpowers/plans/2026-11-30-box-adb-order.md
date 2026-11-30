# BOX ADB Order Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add an automatically populated `STT ADB` column beside the fixed BOX port number.

**Architecture:** A pure mapper pairs present BOX channels with current ADB ordinals. `BoxStatus` carries the resulting nullable ordinal array and BoxPage renders it.

**Tech Stack:** .NET 8, xUnit, React 19, TypeScript.

**Spec:** `docs/superpowers/specs/2026-11-30-box-adb-order-design.md`

## Global Constraints

- Keep BOX port STT fixed at `01`–`20`.
- Show only ADB ordinal; unmatched channels show `—`.
- Do not power-cycle ports while mapping.

## Review Focus

- Sparse BOX channels map consecutively.
- More BOX channels than ADB devices leave unmatched channels null.
- Disconnected BOX returns no ADB ordinals.
- The mobile layout remains readable.
- Existing BOX controls remain unchanged.

---

### Task 1: ADB ordinal mapping

**Files:**
- Create: `H2PHONE.Core/Services/Box/BoxAdbOrderMapper.cs`
- Test: `H2PHONE.Core.Tests/Services/Box/BoxAdbOrderMapperTests.cs`

**Interfaces:**
- Produces: `int?[] BoxAdbOrderMapper.Map(bool[] boardPresent, int adbDeviceCount)`.

- [ ] Write tests for sparse channels and fewer ADB devices.
- [ ] Run tests and verify they fail because the mapper is missing.
- [ ] Implement the minimal mapper.
- [ ] Run tests and verify they pass.

### Task 2: Status and UI integration

**Files:**
- Modify: `H2PHONE.Core/Services/Android/ADBService.cs`
- Modify: `H2PHONE.Core/Services/Box/BoxControlService.cs`
- Modify: `H2PHONE.Web/src/types/box.type.ts`
- Modify: `H2PHONE.Web/src/pages/BoxPage/index.tsx`

**Interfaces:**
- Consumes: `BoxAdbOrderMapper.Map`.
- Produces: `BoxStatus.AdbOrdinals` / `BoxStatus.adbOrdinals`.

- [ ] Add a cheap active ADB count and include mapped ordinals in BOX snapshots.
- [ ] Add the `STT ADB` desktop/mobile column without changing BOX STT.
- [ ] Run .NET tests and the web build.

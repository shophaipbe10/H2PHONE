# Coordinated ADB Restart Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Defer an automatic ADB server restart until active workflow cycles reach a safe shared boundary.

**Architecture:** A singleton coordinator captures active workflow participants when unauthorized is detected. Cycle runners join its barrier between cycles; after all participants arrive/finish, or after two minutes, an injected controller restarts ADB once and releases them.

**Tech Stack:** .NET 8, ASP.NET Core hosted services, xUnit.

**Spec:** `docs/superpowers/specs/2026-11-30-coordinated-adb-restart-design.md`

## Global Constraints

- Never restart ADB immediately from device enumeration.
- Never interrupt a node under normal barrier operation.
- Maximum pending wait is two minutes.
- A continuous unauthorized state schedules at most one restart.
- BOX P30 is not involved.

## Review Focus

- Multiple workflow devices arrive at different times and only one restart occurs.
- A workflow that finishes before reaching the barrier does not block reset.
- Cancellation releases a waiting workflow without canceling the shared reset.
- Timeout triggers exactly one reset if a participant is stuck.
- Repeated unauthorized polls do not enqueue repeated resets.

---

### Task 1: ADB restart coordinator

**Files:**
- Create: `H2PHONE.Core/Services/Android/IAdbServerController.cs`
- Create: `H2PHONE.Core/Services/Android/AdbServerController.cs`
- Create: `H2PHONE.Core/Services/Android/AdbRestartCoordinator.cs`
- Test: `H2PHONE.Core.Tests/Services/Android/AdbRestartCoordinatorTests.cs`

**Interfaces:**
- Consumes: `WorkflowCancellationService.GetRunningDeviceIds()`.
- Produces: `RequestAsync(CancellationToken)`, `WaitAtCycleBoundaryAsync(string, CancellationToken)`, and `IsPending`.

- [ ] Write failing tests for staggered arrivals, finished participants, cancellation, timeout, and duplicate requests.
- [ ] Run the focused tests and verify RED.
- [ ] Implement the coordinator and injectable server controller.
- [ ] Run the focused tests and verify GREEN.

### Task 2: Unauthorized detection and workflow barrier integration

**Files:**
- Modify: `H2PHONE.Core/Services/Android/ADBService.cs`
- Modify: `H2PHONE.Server/Services/Devices/DeviceStatusMonitorService.cs`
- Modify: `H2PHONE.Core/Services/WorkFlow/WorkflowService.cs`
- Modify: `H2PHONE.Server/Program.cs`
- Test: `H2PHONE.Core.Tests/Services/Android/AdbUnauthorizedStateTests.cs`

**Interfaces:**
- Consumes: coordinator APIs from Task 1.
- Produces: edge-triggered coordinated restart and inter-cycle waiting status.

- [ ] Write failing tests for unauthorized line recognition and edge-trigger policy.
- [ ] Run the focused tests and verify RED.
- [ ] Integrate monitor detection, DI registration, and cycle-boundary waiting.
- [ ] Run focused tests and verify GREEN.
- [ ] Run the complete Core test suite and Release solution build.

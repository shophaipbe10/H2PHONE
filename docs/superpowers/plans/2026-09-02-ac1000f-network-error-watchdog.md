# AC1000F Network Error Watchdog Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a workflow node that treats a matching network-error element as a failed cycle and safely reboots the AC1000F modem after three consecutive matches per device.

**Architecture:** Core owns the workflow-facing reboot contract, per-device watchdog, node configuration, and execution behavior. Server supplies the singleton AC1000F HTTP implementation with cookie authentication, retry-on-401, concurrency exclusion, and cooldown; Web supplies the new node editor UI.

**Tech Stack:** .NET 8, ASP.NET Core dependency injection, HttpClient/CookieContainer, xUnit, React 19, TypeScript, Ant Design 5, Tailwind CSS 3.4.

**Spec:** `docs/superpowers/specs/2026-09-02-ac1000f-network-error-watchdog-design.md`

## Global Constraints

- Modem base URL is `http://192.168.1.2`; credentials are private service constants and never logged or returned.
- Only `rebootFlag0=1` is permitted; `rebootFlag1` and `rebootFlag2` must always be zero.
- Each matched element is a failed workflow iteration; the third consecutive match per device requests reboot and is still a failure.
- A missing element succeeds and resets only that device's watchdog count.
- Existing `click_element` behavior and generic workflow-cycle error behavior remain unchanged.

---

### Task 1: Core reboot contract and per-device watchdog

**Files:**
- Create: `H2PHONE.Core/Services/Network/ModemRebootResult.cs`
- Create: `H2PHONE.Core/Services/Network/IModemRebootService.cs`
- Create: `H2PHONE.Core/Services/Network/NetworkErrorWatchdog.cs`
- Create: `H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj`
- Create: `H2PHONE.Core.Tests/Services/Network/NetworkErrorWatchdogTests.cs`
- Modify: `H2PHONE.slnx`

**Interfaces:**
- Produces: `Task<ModemRebootResult> IModemRebootService.RebootAsync(CancellationToken cancellationToken = default)`.
- Produces: `Task<NetworkErrorWatchdogResult> NetworkErrorWatchdog.RecordErrorAsync(string deviceId, CancellationToken cancellationToken)` and `void Reset(string deviceId)`.

- [ ] **Step 1: Write failing watchdog tests**

Test a fake `IModemRebootService` against real `NetworkErrorWatchdog`: first and second records return counts one and two without reboot, third calls reboot once, device IDs are independent, and `Reset` restarts a device at count one.

- [ ] **Step 2: Run the focused tests and verify RED**

Run: `dotnet test H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj --filter FullyQualifiedName~NetworkErrorWatchdogTests`

Expected: build/test failure because the contract and watchdog do not exist.

- [ ] **Step 3: Implement the minimal Core types**

Use a locked case-insensitive dictionary for per-device counters. On count three call the injected service. Reset the count after `Success`, `AlreadyRebooting`, or `CooldownActive`; retain count three after `AuthenticationFailed` or `ModemUnavailable` so the next error retries. Return the observed count, whether reboot was requested, and the optional reboot result.

- [ ] **Step 4: Run focused tests and verify GREEN**

Run the Task 1 test command and require all tests to pass.

- [ ] **Step 5: Commit Task 1**

```bash
git add H2PHONE.Core H2PHONE.Core.Tests H2PHONE.slnx
git commit -m "feat: add network error watchdog contract"
```

### Task 2: AC1000F modem reboot protocol

**Files:**
- Create: `H2PHONE.Server/Services/Network/Ac1000FModemRebootService.cs`
- Create: `H2PHONE.Server.Tests/H2PHONE.Server.Tests.csproj`
- Create: `H2PHONE.Server.Tests/Services/Network/Ac1000FModemRebootServiceTests.cs`
- Modify: `H2PHONE.slnx`

**Interfaces:**
- Consumes: `IModemRebootService` and `ModemRebootResult` from Task 1.
- Produces: `Ac1000FModemRebootService : IModemRebootService` plus an internal/testable constructor accepting an HTTP transport, clock/cooldown inputs as needed without exposing credentials.

- [ ] **Step 1: Write failing protocol tests**

Use a recording fake HTTP handler. Assert the initial expected 401 session acquisition, login marker, verification marker, exact seven-field POST payload, reset flags fixed to zero, one reauthentication retry after an authenticated 401, response mapping, connection loss after POST as success, non-blocking concurrent result, and cooldown result.

- [ ] **Step 2: Run the focused tests and verify RED**

Run: `dotnet test H2PHONE.Server.Tests/H2PHONE.Server.Tests.csproj --filter FullyQualifiedName~Ac1000FModemRebootServiceTests`

Expected: build/test failure because the service does not exist.

- [ ] **Step 3: Implement the safe modem service**

Keep URL, username, and supplied password in private constants. Create and preserve a `CookieContainer`; never interpolate credentials into log or result strings. Authenticate and verify exact firmware markers, retry once on 401, submit an immutable `FormUrlEncodedContent` payload containing `rebootFlag0=1`, `rebootFlag1=0`, and `rebootFlag2=0`. Use `SemaphoreSlim.WaitAsync(0, cancellationToken)` and a five-minute monotonic cooldown. Distinguish caller cancellation from transport disconnection after POST.

- [ ] **Step 4: Run focused tests and verify GREEN**

Run the Task 2 test command and require all tests to pass.

- [ ] **Step 5: Commit Task 2**

```bash
git add H2PHONE.Server H2PHONE.Server.Tests H2PHONE.slnx
git commit -m "feat: implement AC1000F modem reboot service"
```

### Task 3: Network-error workflow node execution

**Files:**
- Modify: `H2PHONE.Core/Models/Workflow/WorkflowNodeConfigs.cs`
- Modify: `H2PHONE.Core/Services/WorkFlow/WorkflowNodeExecutor.cs`
- Modify: `H2PHONE.Core/Services/WorkFlow/WorkflowService.cs`
- Modify: `H2PHONE.Server/Program.cs`
- Create: `H2PHONE.Core.Tests/Services/WorkFlow/NetworkErrorCheckNodeTests.cs`

**Interfaces:**
- Consumes: `NetworkErrorWatchdog.RecordErrorAsync` and `.Reset` from Task 1.
- Produces: node type `network_error_check` with selector configuration matching `click_element`.

- [ ] **Step 1: Write failing node behavior tests**

Test that no match resets the watchdog and succeeds; a match never taps, records an error, exposes the failed-node details, and sets the existing cycle-restart signal; the third match invokes the modem service exactly once and remains failed.

- [ ] **Step 2: Run focused tests and verify RED**

Run: `dotnet test H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj --filter FullyQualifiedName~NetworkErrorCheckNodeTests`

Expected: failure because `network_error_check` is unknown.

- [ ] **Step 3: Implement minimal node integration**

Add `NetworkErrorCheckConfig`, inject the watchdog into `WorkflowNodeExecutor`, dispatch the new node type, and reuse `WorkflowElementHelper.FindElementAsync`. On absence reset and return. On match record the error, raise a dedicated exception, and ensure `RunNodeSafeAsync` selects the existing immediate `restartWorkflowCycle` path for this node without requiring the generic checkbox. Register the singleton implementation and watchdog in `Program.cs`.

- [ ] **Step 4: Run focused and Core tests and verify GREEN**

Run:

```bash
dotnet test H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj
dotnet test H2PHONE.Server.Tests/H2PHONE.Server.Tests.csproj
```

- [ ] **Step 5: Commit Task 3**

```bash
git add H2PHONE.Core H2PHONE.Core.Tests H2PHONE.Server/Program.cs
git commit -m "feat: add network error workflow node"
```

### Task 4: Workflow editor UI

**Files:**
- Modify: `H2PHONE.Web/src/types/workFlow.type.ts`
- Modify: `H2PHONE.Web/src/pages/WorkFlowPage/constants.tsx`
- Modify: `H2PHONE.Web/src/pages/WorkFlowPage/_components/AdbFlowNode/index.tsx`
- Modify: `H2PHONE.Web/src/pages/WorkFlowPage/_components/NodeConfigPanel/index.tsx`
- Test: existing TypeScript compiler, ESLint, and Vite build

**Interfaces:**
- Consumes/produces JSON node type `network_error_check` and fields `by`, `value`, `timeoutSeconds`, `autoScroll`, `maxScrollAttempts`.

- [ ] **Step 1: Add the TypeScript contract first and verify the UI is RED**

Add `network_error_check` only to the `AdbNodeType` union, then run `npm run build` from `H2PHONE.Web`. Expected: exhaustive record errors identify missing palette/default/node metadata.

- [ ] **Step 2: Add palette, defaults, node card metadata, and form**

Label the node `Kiểm tra lỗi mạng`, reuse the existing blue workflow styling and selector help, and use AntD `Checkbox` for auto-scroll. Include explanatory text that a match is a failed iteration and the third consecutive match triggers modem reboot. Ensure the form remains one column at phone widths.

- [ ] **Step 3: Run lint and build**

Run from `H2PHONE.Web`:

```bash
npm run lint
npm run build
```

Expected: both exit zero; documented third-party bundle warnings are acceptable.

- [ ] **Step 4: Commit Task 4**

```bash
git add H2PHONE.Web/src
git commit -m "feat: add network error node editor"
```

### Task 5: Full verification and safety audit

**Files:**
- Modify only files required to correct verification failures.

**Interfaces:**
- Consumes all earlier tasks; produces a release-ready integrated feature.

- [ ] **Step 1: Run all .NET tests and builds**

```bash
dotnet test H2PHONE.slnx
dotnet build H2PHONE.slnx --no-restore
```

- [ ] **Step 2: Run Web lint and production build**

```bash
cd H2PHONE.Web
npm run lint
npm run build
```

- [ ] **Step 3: Audit secrets and dangerous flags**

Run repository searches confirming modem credentials appear only in private service constants, no credential is logged, `rebootFlag1=1` and `rebootFlag2=1` never occur, and the POST payload exactly matches the approved normal reboot fields.

- [ ] **Step 4: Review the final diff**

Run `git diff --check`, inspect `git status --short`, and review changes for unrelated edits or generated build artifacts.

- [ ] **Step 5: Commit verification fixes if any**

```bash
git add <only verified source/test files>
git commit -m "test: verify network error modem watchdog"
```

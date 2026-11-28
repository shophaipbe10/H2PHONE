# AUTO LOGIN Selected Code Set Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make Login preparation use the workflow cycle's selected `codeConfigId`, shared with Reg and No Reg, instead of a code set named `AUTO LOGIN`.

**Architecture:** Extract the selected-code-set lookup into a small internal resolver owned by `WorkflowService`, then call it from Login preparation. Test the resolver with real provider configuration objects so arbitrary names work, name-based fallback is impossible, and missing selections produce the intended validation error.

**Tech Stack:** C# 12, .NET 8, xUnit

**Spec:** `docs/superpowers/specs/2026-11-28-auto-login-selected-code-set-design.md`

## Global Constraints

- One workflow-cycle `codeConfigId` is the shared code source for Reg, No Reg, and Login.
- Do not add a separate Login selector or change the UI.
- Do not fall back to any code-set name, including `AUTO LOGIN`.
- Preserve existing Reg and No Reg quota behavior.

## Review Focus

- Selected set has an arbitrary name: Login resolves it by ID.
- Another set is named `AUTO LOGIN`: Login still uses the selected ID.
- `codeConfigId` is null or blank: fail with a clear selected-set error.
- Selected ID no longer exists: fail with the same clear selected-set error.
- ID casing differs: preserve the existing case-insensitive ID semantics.

---

### Task 1: Resolve Login code set by workflow selection

**Files:**
- Create: `H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj`
- Create: `H2PHONE.Core.Tests/Services/WorkFlow/WorkflowServiceCodeSetTests.cs`
- Modify: `H2PHONE.slnx`
- Modify: `H2PHONE.Core/Services/WorkFlow/WorkflowService.cs:425-428`

**Interfaces:**
- Consumes: `WorkflowCycleConfig.CodeConfigId`, `ProviderConfig.CodeConfigs`
- Produces: `internal static CodeSetConfig ResolveSelectedCodeSet(WorkflowCycleConfig cycle, ProviderConfigModel provider)`

- [ ] **Step 1: Write failing resolver tests**

Add xUnit cases asserting that `ResolveSelectedCodeSet` returns the set whose ID equals `cycle.CodeConfigId` even when its name is `LOGIN` and another set is named `AUTO LOGIN`; ID comparison is case-insensitive; null, blank, and unknown IDs throw `ArgumentException` containing `Không tìm thấy bộ code mặc định đã chọn`.

- [ ] **Step 2: Run the focused tests and verify RED**

Run: `dotnet test H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj --filter WorkflowServiceCodeSetTests`

Expected: compilation failure because `ResolveSelectedCodeSet` does not exist.

- [ ] **Step 3: Implement and integrate the resolver**

Add `ResolveSelectedCodeSet` to `WorkflowService`, matching IDs with `StringComparison.OrdinalIgnoreCase` and throwing `ArgumentException("Không tìm thấy bộ code mặc định đã chọn")` when unresolved. Replace the name-based lookup in `PrepareLoginJobsAsync` with this resolver.

- [ ] **Step 4: Run focused tests and verify GREEN**

Run: `dotnet test H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj --filter WorkflowServiceCodeSetTests`

Expected: all resolver tests pass with zero warnings or errors.

- [ ] **Step 5: Run repository verification**

Run: `dotnet test H2PHONE.Core.Tests/H2PHONE.Core.Tests.csproj`

Run: `dotnet build H2PHONE.slnx --no-restore`

Expected: both commands exit 0.

- [ ] **Step 6: Inspect the diff**

Confirm no UI, Reg/No Reg planning logic, database file, or unrelated user changes were modified.

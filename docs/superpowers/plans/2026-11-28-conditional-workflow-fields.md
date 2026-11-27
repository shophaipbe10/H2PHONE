# Conditional Workflow Fields Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Require each dependent workflow field only while its controlling workflow-cycle checkbox is enabled.

**Architecture:** Keep the current `Form.useWatch` and conditional mounting behavior. Add `required` to the two dependent `FloatingField` instances so the shared field component owns validation and required-state presentation.

**Tech Stack:** React 19, TypeScript, Ant Design 5, shared `FloatingField`

**Spec:** `docs/superpowers/specs/2026-11-28-conditional-workflow-fields-design.md`

## Global Constraints

- Preserve existing business logic, form paths, values, and payloads.
- Reuse the existing `FloatingField` required behavior.
- A hidden dependent field must not remain required.

## Review Focus

- Enabled next-day continuation with no workflow must fail validation.
- Disabled next-day continuation must not validate the hidden workflow field.
- Enabled child-workflow trigger with no schedule group must fail validation.
- Disabled child-workflow trigger must not validate the hidden schedule-group field.
- Existing saved values must remain intact when a checkbox is toggled off and back on.

---

### Task 1: Conditional required workflow fields

**Files:**
- Modify: `H2PHONE.Web/src/pages/WorkFlowPage/_components/NodeConfigPanel/NodeConfigCommon.tsx`
- Modify: `H2PHONE.Web/src/pages/WorkFlowPage/_components/NodeConfigPanel/index.tsx`
- Modify: `H2PHONE.Web/src/pages/WorkFlowPage/helper.ts`

**Interfaces:**
- Consumes: Existing `FloatingField` `required` prop and existing checkbox-driven conditional rendering.
- Produces: Conditional required validation without new APIs or data structures.

- [ ] **Step 1: Confirm the current validation gap**

Inspect both dependent fields and verify that each is conditionally mounted but lacks `required`.

- [ ] **Step 2: Add minimal validation declarations**

Add `required` to `workflowCycle.waitingWorkflowId` in `NodeConfigCommon.tsx` and to `workflowCycle.triggerRule.scheduleGroupId` in `index.tsx`.

Also enforce both conditional requirements in `getWorkflowValidationError`, because node configuration is auto-persisted and does not submit through `Form.validateFields()`.

- [ ] **Step 3: Run targeted lint**

Run: `npx eslint src/pages/WorkFlowPage/_components/NodeConfigPanel/NodeConfigCommon.tsx src/pages/WorkFlowPage/_components/NodeConfigPanel/index.tsx`

Expected: exit code 0.

- [ ] **Step 4: Run the production build**

Run: `npx vite build`

Expected: exit code 0; existing third-party warnings are acceptable.

- [ ] **Step 5: Review the diff**

Confirm the diff contains only the two `required` props plus the approved documentation.

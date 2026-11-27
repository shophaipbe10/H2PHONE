# Pretty-print Provider JSON on Save Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pretty-print valid JSON in provider request header/body fields when saving configuration while preserving non-JSON text exactly.

**Architecture:** Add a small pure formatter for JSON-like string values and a provider-config mapper that applies it only to request fields whose names end in `Headers` or `Body`, plus the unprefixed IP lookup `headers` and `body`. Call that mapper in the page save pipeline after existing normalization and before ordering/API submission.

**Tech Stack:** TypeScript 6, React 19, Ant Design Form, Node test runner, Vite 8

**Spec:** `docs/superpowers/specs/2026-11-28-pretty-print-provider-json-on-save-design.md`

## Global Constraints

- Serialize valid JSON with two-space indentation.
- Preserve invalid JSON, plain text, empty strings, whitespace-only values, and non-string values unchanged.
- Do not change validation, API contracts, provider ordering, placeholders, or unrelated fields.

## Review Focus

- JSON objects and arrays must both format correctly.
- Whitespace-only and malformed values must retain their exact bytes.
- Template placeholders inside otherwise valid JSON strings must survive serialization.
- All prefixed request fields (`getBalance*`, `getProxy*`, `getAccount*`, `getPhone*`, `getOtp*`) must be covered.
- Unrelated string fields such as response paths and URLs must remain unchanged.

---

### Task 1: Provider request JSON formatter

**Files:**
- Create: `H2PHONE.Web/src/utils/providerRequestJson.ts`
- Create: `H2PHONE.Web/src/utils/providerRequestJson.test.ts`
- Modify: `H2PHONE.Web/src/pages/ProviderConfigPage/index.tsx`

**Interfaces:**
- Produces: `formatJsonString(value: string): string`
- Produces: `formatProviderRequestJson(config: ProviderConfig): ProviderConfig`

- [ ] **Step 1: Write failing tests** for objects, arrays, templates in JSON strings, whitespace-only input, malformed/plain text, every provider request prefix, IP lookup fields, and unrelated-field preservation.
- [ ] **Step 2: Run `node --test src/utils/providerRequestJson.test.ts`** and verify it fails because the formatter module is missing.
- [ ] **Step 3: Implement the two pure formatter functions** using `JSON.parse`/`JSON.stringify(parsed, null, 2)` and immutable provider mapping restricted to header/body field names.
- [ ] **Step 4: Re-run the focused Node test** and verify all cases pass.
- [ ] **Step 5: Insert `formatProviderRequestJson(...)` into `handleSave`** immediately after `normalizeProviderConfig(...)`, before priority remapping and `form.setFieldsValue`.
- [ ] **Step 6: Run verification:** focused Node test, `npx eslint src/utils/providerRequestJson.ts src/utils/providerRequestJson.test.ts src/pages/ProviderConfigPage/index.tsx`, and `npm run build`.

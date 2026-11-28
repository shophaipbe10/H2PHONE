# AUTO LOGIN selected code set design

## Intent

AUTO LOGIN must use the code set selected in the workflow-cycle node instead of requiring a provider code set named `AUTO LOGIN`.
The workflow-cycle node has one `codeConfigId`, and that selected code set is the shared source for all three run types: Reg, No Reg, and Login.

## Scope

- Resolve the saved workflow cycle's `codeConfigId` against the current provider configuration when preparing Login jobs.
- Use that resolved code set for enabled codes, account-type mapping, and Login statistics preparation.
- Keep Reg, No Reg, and Login on the same selected code set; rules may change run type, account type, and workflow assignment, but not the code set.
- Return a clear error when the selected code set no longer exists.
- Keep the existing workflow editor and run dialog unchanged.

## Non-goals

- No separate code-set selector for Login.
- No changes to Reg or No Reg quota behavior.
- No fallback to a code-set name, including `AUTO LOGIN`.

## Approaches considered

1. Use the workflow cycle's existing `codeConfigId` for all run types. Selected because it matches the current UI and the user's choice.
2. Add a separate Login code-set field. Rejected because it adds unnecessary configuration and UI changes.

## Verification

Add a regression test proving that Login preparation accepts an arbitrarily named selected code set and does not select another set merely because it is named `AUTO LOGIN`. Run the relevant backend tests and build.

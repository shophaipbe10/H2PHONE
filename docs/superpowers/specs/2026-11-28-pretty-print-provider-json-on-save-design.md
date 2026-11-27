# Pretty-print provider JSON on save

## Intent

Make provider request configuration easier to read after saving by formatting JSON-shaped header and body fields without changing their meaning or rejecting plain-text bodies.

## Scope

- On **Save configuration**, inspect every provider request `headers` and `body` field, including prefixed request variants that use the shared `RequestExtraFields` component.
- If a non-empty string parses as JSON, serialize it with two-space indentation before sending the payload and updating the form.
- Preserve empty strings, whitespace-only values, plain text, template-containing text that is not valid JSON, and malformed JSON exactly as entered.
- Do not change validation, API contracts, provider ordering, variable placeholders, or unrelated fields.

## Approaches considered

1. **Normalize centrally in the save payload (selected).** Recursively format only known request JSON/text field names while constructing the normalized provider config. This covers all provider types and keeps the textarea component presentation-only.
2. Format each textarea on blur. This gives earlier feedback but causes cursor/value changes while editing and duplicates behavior across fields.
3. Format only the two visible base fields. This is simpler but misses prefixed request variants that reuse the same component.

## Verification

- Unit tests cover valid JSON objects/arrays, whitespace, plain text, malformed JSON, and nested/prefixed request fields.
- Run the focused test, full frontend test suite, ESLint for changed files, and the Vite production build.

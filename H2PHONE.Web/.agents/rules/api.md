# API and Logic Rules

- UI work must not change business behavior unless explicitly requested.
- Preserve endpoint URLs, methods, payload keys, response mapping, and service contracts.
- Preserve Redux, RTK Query hooks, loading state, and error handling.
- Preserve Form field names and nested `NamePath` values.
- Preserve validation semantics when replacing AntD inputs with `FloatingField`.
- Preserve default values and `Form.useWatch` behavior.
- Every `FloatingField` inside `Form.List` must provide `watchName` using the complete form path: list root, `field.name`, and property name. The `watchName` must reference the same field, not a sibling.
- Register hidden form values with `src/components/FloatingField/components/HiddenFormField`; do not use a plain hidden `Form.Item` plus `Input`, including for IDs in `Form.List`.
- Always await `form.validateFields()`. Use `catch (error: any)`, detect validation errors with `isFormValidateError(error)`, call `scrollToFirstError({ error, form, scrollBody: scrollBodyRef.current })` from `src/utils/formScrollToError.ts`, then return. Report every remaining submit/API error with `notiError(error)` or `notiError(error, fallbackMessage)`; do not re-throw it from a user-facing form submit handler.
- For a scrollable form body, declare `const scrollBodyRef = useRef<HTMLDivElement | null>(null)` and attach `ref={scrollBodyRef}` to the element that actually owns `overflow-y-auto`/vertical scrolling. Passing an unattached ref or attaching it to a non-scrolling wrapper is invalid because `scrollToFirstError` will not be able to move the form body.
- Do not rename exported types or API model properties for visual cleanup.
- Keep hidden identifier fields required by dynamic `Form.List` items.

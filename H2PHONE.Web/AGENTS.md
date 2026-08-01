# H2 PHONE — UI Design Instructions

AI agents working in this repository must read and follow this file before changing UI code.

## Product identity

- Product name: **H2 PHONE**.
- The application is a device-management dashboard for ADB devices, workflow, proxy providers, Gmail providers, and Phone/OTP providers.
- Preserve all existing business logic, API calls, payloads, Redux state, hooks, form field names, validation, and TypeScript types unless the user explicitly requests a logic change.

## Technology constraints

- Use **Tailwind CSS 3.4.18**. Do not upgrade to Tailwind 4 without explicit permission.
- Tailwind is configured through `tailwind.config.cjs` and `postcss.config.cjs`.
- Global CSS begins with:

  ```css
  @tailwind base;
  @tailwind components;
  @tailwind utilities;
  ```

- The component library is Ant Design 5.
- Never target generated AntD hashes such as `css-dev-only-do-not-override-*`; those hashes are unstable.
- Do not add broad global overrides such as `.ant-input`, `.ant-card`, `.ant-modal-content`, or `.ant-btn-primary`.
- AntD selectors must be scoped below a stable page/component class, for example:

  ```css
  .change-phone-config-form .ant-select-single {
  }
  .devices-table .ant-table {
  }
  .workflow-run-modal .ant-modal-content {
  }
  ```

- Portal content must receive a stable AntD class through `rootClassName`, `popupClassName`, or the equivalent API.

## Shared and reusable code

- Functions, hooks, components, types, constants, and other logic used by more than one page or feature must be extracted into an appropriate shared module instead of being duplicated locally.
- Before adding a local helper, search the repository for an existing equivalent and reuse or extend it when appropriate.
- Place reusable utilities under `src/utils`, reusable hooks under the shared hooks directory, and reusable UI under `src/components`; use a feature-local shared module only when the code is specific to that feature.
- Keep page-local helpers local only when they are genuinely specific to that page and are not expected to be reused.
- When duplicate reusable logic is discovered during a change, consolidate it into one shared implementation without changing existing business behavior.

## Source organization

- Keep TypeScript domain models, API request/response contracts, DTOs, and shared prop/value types under `src/types`. Service files must import these types instead of declaring business types beside endpoint definitions.
- Feature-local component props may stay beside the component only when they are private to that component and are not API/domain contracts.
- Use the singular folder `src/cache` for client-side cache modules. Keep cache storage, lookup, invalidation, and cache-key behavior out of page components and API service files.
- Split device transformation and PATCH-payload construction out of `devices.service.ts`. Put reusable pure transformations under `src/utils` and their related contracts under `src/types`.
- Shared response-unwrapping logic must use `getResponseData` from `src/utils/apiResponse.ts`. Do not redeclare an equivalent helper inside a service.
- General-purpose reusable helpers belong in `src/utils`; do not duplicate the same helper across pages or services.

## API services and RTK Query cache

- All API endpoints must share the single RTK Query slice exported from `src/services/baseApi.ts`.
- Define feature services with `baseApi.injectEndpoints()`. Do not create an additional `createApi()` slice for each service.
- Declare `tagTypes` centrally on `baseApi`. Queries must use `providesTags`, and mutations must use `invalidatesTags`, whenever a mutation changes cached query data.
- Because all endpoints use the same API slice, a mutation may invalidate tags provided by endpoints declared in another service file. Prefer declarative `invalidatesTags` on the mutation over manual page-level refetching.
- When imperative invalidation is genuinely required, dispatch `baseApi.util.invalidateTags(...)` directly or through one shared cache-invalidation hook. Do not couple a page to another feature service solely to access its API utility object.
- Register only the `baseApi.reducer` and `baseApi.middleware` in the Redux store. Injected services must not add separate reducers or middleware.
- Keep API response transformation in the service layer. Pages and components should consume normalized data and must not repeat `{ data: ... }` unwrapping.
- Load truly application-wide bootstrap data from the shared layout boundary such as `MainLayout`. Keep data used by only one page in that page or its feature hook; do not make `MainLayout` call every API unconditionally.

## Theme

- The UI is light-only. Do not introduce dark-theme surfaces.
- Main background: `#f5f7fb` / `var(--bg-base)`.
- Layout background: `#f8fafc` / `var(--bg-layout)`.
- Cards and panels: white.
- Primary: `#2563eb` / `var(--theme-primary)`.
- Primary dark: `#1d4ed8` / `var(--theme-secondary)`.
- Accent: `#60a5fa` / `var(--theme-accent)`.
- Standard UI border: `#AAD6FF` / `var(--border-default)`.
- Section shadow:

  ```text
  shadow-[0px_4px_4px_0px_#ACC9FF99]
  ```

- Main text: `#0f172a` / `var(--text-primary)`.
- Secondary text: `#334155` / `var(--text-secondary)`.
- Supporting text: `#64748b` / `var(--text-tertiary)`.
- Hover surface: `#eff6ff` / `var(--bg-hover)`.
- Selected surface: `#dbeafe` / `var(--bg-active)`.

Do not use dark hard-coded colors such as `#020617`, `#0b1220`, `#111827`, `bg-slate-900`, or `bg-gray-900` for application surfaces.

## Layout and spacing

- Default spacing between fields and sibling controls is `gap-4`.
- Use `gap-3` only for compact toolbars, badges, or tightly related actions.
- Large page headers, main cards, and page/feature sections use `rounded-2xl`. Do not use `rounded-3xl` for application containers.
- Page and feature sections use `rounded-2xl`. Reserve `rounded-xl` for nested items, rule rows, input groups, and compact blocks inside a section.
- Standard section appearance:

  ```tsx
  <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
  ```

- Main white cards normally use:

  ```text
  rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]
  ```

- Split long forms into named sections. Do not render a dense uninterrupted wall of fields.
- Form grids must be responsive: one column on small screens, two or more columns only when enough width is available.

## Responsive design

- Every UI change must be responsive across phone, tablet, laptop, and desktop widths. Mobile support is mandatory, not optional.
- Design mobile-first. Start with a usable single-column layout, then add `sm:`, `md:`, `lg:`, or wider breakpoint behavior only when enough space is available.
- Support narrow phone screens down to 320px without page-level horizontal overflow, clipped content, overlapping controls, or inaccessible actions.
- Toolbars and action groups must wrap or stack on small screens. Important mobile actions should normally use the full available width when stacking improves usability.
- Do not force fixed widths that exceed the viewport. Prefer `w-full`, `max-w-*`, `min-w-0`, responsive grids, wrapping, and breakpoint-specific widths.
- Long IDs, device names, labels, messages, and other dynamic text must wrap, truncate, or scroll within a deliberately bounded container without breaking the page layout.
- Desktop tables must provide an intentional mobile representation. Use the existing `ListCardTable` pattern for phone layouts unless a different mobile presentation is explicitly required.
- Modals and drawers must fit phone viewports. Their body must remain scrollable, headers and footers must not hide content, and action buttons must remain reachable at narrow widths.
- Forms must use one column on phones. Multi-column layouts may begin only at a breakpoint where labels and controls remain readable without compression.
- Never treat browser shrinking alone as responsive verification. Before handing off UI work, inspect the layout logic at representative widths of 320px, 375px, 768px, and a desktop width.

## Form controls

- Use `src/components/FloatingField` for visible text, password, number, textarea, date/time, and select controls.
- Reuse `STYLES.DEFAULT` from `src/components/FloatingField/floating-presets.tsx`.
- Do not edit `FloatingField` merely to style one page. Apply page-specific fixes through a stable page/form scope.
- Every `FloatingField` rendered inside an AntD `Form.List` must set `watchName` to the field's full form path. Include the list root, `field.name`, and the property name; do not point `watchName` at a sibling field. Example:

  ```tsx
  <Form.List name={['api', 'headers']}>
    {(fields) =>
      fields.map((field) => (
        <FloatingField
          name={[field.name, 'key']}
          watchName={['api', 'headers', field.name, 'key']}
          label="Header key"
          style={STYLES.DEFAULT}
        />
      ))
    }
  </Form.List>
  ```

- Keep `FloatingField`'s existing base/focus colors unless the user explicitly asks to change them:

  ```text
  border-[#A3CCFF] focus:border-[#2350DB]
  ```

- Keep Checkbox, Switch, upload, and other unsupported controls as AntD components.
- When a hidden value must be registered in an AntD form, use `src/components/FloatingField/components/HiddenFormField`. Do not create hidden registrations with plain `Form.Item` and `Input`, including hidden IDs inside `Form.List`.
- Always `await` form validation. Do not call `form.validateFields()` without awaiting its result.
- Catch validation failures with `isFormValidateError` and scroll to the first invalid field with `scrollToFirstError` from `src/utils/formScrollToError.ts`. Forms with a scrollable body must pass the body element through `scrollBodyRef.current`:

  ```tsx
  const scrollBodyRef = useRef<HTMLDivElement | null>(null)

  // Attach the ref to the element that actually owns the vertical scroll.
  <div ref={scrollBodyRef} className="overflow-y-auto">
    {/* Form content */}
  </div>

  try {
    const values = await form.validateFields()
    // Continue with the validated values.
  } catch (error: any) {
    if (isFormValidateError(error)) {
      scrollToFirstError({
        error,
        form,
        scrollBody: scrollBodyRef.current,
      })
      return
    }

    notiError(error)
  }
  ```

- After handling form-validation errors, report every remaining submit/API error with `notiError(error)` (or `notiError(error, fallbackMessage)` when a specific fallback is useful). Do not re-throw it from a user-facing form submit handler.

- Declaring `scrollBodyRef` is required when the form body scrolls. Attach it to the actual `overflow-y-auto`/scrollable container; do not attach it to a non-scrolling wrapper, otherwise `scrollToFirstError` cannot scroll the form body.

## Buttons

- Prefer `src/components/GradientButton` for user-facing actions.
- Available variants:
  - `primary`: main save/change/run action.
  - `secondary`: alternate blue action.
  - `success`: successful/confirming action.
  - `warning`: random, retry, or cautionary action.
  - `danger`: destructive action.
  - `neutral`: close/cancel action.
- Use its built-in `loading`, `disabled`, `icon`, `size`, and `htmlType` props.
- Neutral close/cancel buttons should normally have:

  ```text
  border border-[#AAD6FF] hover:border-[#2350DB]
  ```

- Do not globally override `.ant-btn-primary`.

## Badges and statuses

- Use `src/components/Badge`; do not introduce new AntD `Tag` usage for status/count UI.
- Available tones: `default`, `blue`, `green`, `success`, `processing`, `warning`, and `error`.
- Reserve white text for colored buttons and surfaces where contrast requires it.

## Tables

- Device tables use the stable class `devices-table`.
- Header background is primary blue with white text.
- Body is white with `#AAD6FF`/theme borders and a light-blue hover.
- Keep status and timestamps in separate semantic columns.
- Dates must use `src/utils/formatDate.ts`; table timestamps normally use:

  ```ts
  formatDate(value, 'date-time')
  ```

## Modals

- Modal surfaces are white with blue accents, `#AAD6FF` borders, and scoped classes.
- All modals in the same feature must use one consistent shell: gradient header with icon/title and the standard red close button, padded light body containing bordered white sections, and a white bordered footer with neutral cancel plus primary action buttons. Reuse an existing feature modal as the visual reference; do not invent a separate modal layout for a new action.
- Modal content should be split into clear sections with `gap-4`.
- Use `FloatingField` for supported visible fields, `Badge` for metadata/status, and `GradientButton` for footer actions.
- Modal portal styling must be scoped using `rootClassName`; Select dropdowns must use a stable popup class when page-specific styling is needed.
- Every destructive delete confirmation must use `src/components/DeleteConfirmModal`. Do not create page-local delete modals, call `Modal.confirm`, or introduce `Popconfirm` for deletion flows.

## Sidebar and navigation

- Brand text is **H2 PHONE**.
- Default menu text is dark slate, hover is primary blue, and selected text/icon is immediately white on a blue gradient.
- Do not transition menu text/icon colors; this prevents a black/old-color flash during route changes.
- Background, shadow, and transform transitions may remain subtle (approximately 150ms).

## Workflow UI

- Workflow canvas is light with a subtle dot grid.
- Palette and configuration panels are white with blue-gray borders.
- Standard nodes are white with blue icon boxes and blue handles.
- Start may use a light green treatment and End may use a light red treatment.
- Avoid multi-color gradients on ordinary workflow nodes.
- Keep workflow-specific CSS in `src/pages/WorkFlow/workflow.css` and scope it through stable workflow/component classes.

## Verification checklist

Before handing off UI changes:

1. Confirm no business logic or payload names changed unintentionally.
2. Search for new unscoped AntD selectors and generated AntD hash selectors.
3. Confirm new visible fields use `FloatingField` where supported.
4. Confirm statuses/counts use `Badge` and actions use `GradientButton` where appropriate.
5. Confirm sections use `gap-4`, `#AAD6FF` borders, and the standard blue shadow where applicable.
6. Run ESLint on changed files.
7. Run `npx vite build`.
8. Treat existing third-party SignalR/Rolldown annotation and bundle-size messages as warnings unless they become build failures.
9. Confirm the changed UI is usable at 320px, 375px, 768px, and desktop widths with no unintended horizontal page overflow, overlap, clipping, or unreachable actions.

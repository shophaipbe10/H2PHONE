# H2 PHONE UI Rules

## Identity and stack

- Brand: **H2 PHONE**.
- Use Tailwind CSS `3.4.18` and Ant Design 5.
- Keep the interface light-only.
- Treat current source components as the primary visual reference.

## Theme

- Primary: `#2563EB`; secondary: `#1D4ED8`; accent: `#60A5FA`.
- Page background: `#F5F7FB`; layout background: `#F8FAFC`; cards: white.
- Standard border: `#AAD6FF` or `var(--border-default)`.
- Standard card shadow: `shadow-[0px_4px_4px_0px_#ACC9FF99]`.
- Primary text: `var(--text-primary)`; secondary: `var(--text-secondary)`; hints: `var(--text-tertiary)`.
- Hover surface: `var(--bg-hover)`.
- Do not introduce dark application surfaces.

## Layout

- Default field/section spacing: `gap-4`.
- Use `gap-2` or `gap-3` only for compact badges, toolbars, and related actions.
- Main cards: `rounded-2xl` or `rounded-3xl`, white, bordered, blue shadow.
- Internal sections: `rounded-xl border border-[#AAD6FF] bg-slate-50/60 p-4`.
- Split long forms into named sections; avoid dense uninterrupted grids.
- Start with one responsive column and expand only when space permits.

## Shared components

- Use `src/components/FloatingField` for visible text, password, number, textarea, date/time, and select fields.
- Reuse `STYLES.DEFAULT`; do not alter `FloatingField` for a single page.
- Keep its established border/focus colors unless explicitly requested.
- Keep unsupported Checkbox, Switch, upload, and hidden ID controls as AntD.
- Use `GradientButton` for visible actions. Select variants semantically: `primary`, `secondary`, `success`, `warning`, `danger`, `neutral`.
- Use `Badge` instead of AntD `Tag` for statuses, metadata, steps, and counts.
- Use `formatDate(value, 'date-time')` for table timestamps.

## Ant Design

- Never target `css-dev-only-do-not-override-*`.
- Never add broad unscoped global overrides such as `.ant-input`, `.ant-card`, `.ant-modal-content`, or `.ant-btn-primary`.
- Scope selectors through stable classes such as `.devices-table`, `.device-random-modal`, or `.change-phone-config-form`.
- Use `rootClassName`, `popupClassName`, or equivalent APIs for portal-rendered UI.

## Page patterns

- Tables: blue headers, white bodies, light-blue hover, semantic columns for status and time.
- Modals: blue-accent header, white body, clear cards/sections, scoped footer actions.
- Sidebar: dark slate default text, blue hover, white selected text/icon on blue gradient; do not transition text/icon color.
- Workflow: light dotted canvas, white palette/config panels, white nodes, blue icons and handles; Start may be green and End red.

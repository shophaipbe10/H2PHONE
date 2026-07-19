---
name: h2-phone-ui
description: Apply and review the H2 PHONE React UI design system. Use for UI construction, refactoring, visual consistency, Ant Design styling, Tailwind layouts, forms, tables, modals, workflow panels, badges, buttons, and responsive page work in this repository.
---

# H2 PHONE UI

Read these repository rules before editing:

- `../../../rules/ui.md` for visual design and component usage.
- `../../../rules/api.md` when UI touches forms, payloads, services, state, or hooks.
- `../../../rules/testing.md` before verification and handoff.

## Workflow

1. Inspect the current component and nearby components before editing; source style overrides older examples.
2. Preserve business logic, form field paths, API payloads, hooks, state, and types.
3. Reuse `FloatingField`, `GradientButton`, and `Badge` for supported UI.
4. Build white cards with `#AAD6FF` borders, blue shadows, rounded corners, and `gap-4`.
5. Split dense forms into named sections with responsive grids.
6. Scope Ant Design CSS through stable page/component classes. Never use generated AntD hashes.
7. Verify changed files with ESLint and run `npx vite build`.

For a full implementation request, follow `.agents/prompts/refactor-ui.md`. For a read-only consistency audit, follow `.agents/prompts/review-ui.md`.

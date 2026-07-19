# Testing and Handoff Rules

1. Inspect `git diff` and preserve unrelated user changes.
2. Search changed UI for generated AntD hashes and unscoped AntD selectors.
3. Confirm visible supported fields use `FloatingField`.
4. Confirm statuses/counts use `Badge` and actions use `GradientButton` where appropriate.
5. Confirm responsive layouts and `gap-4` section spacing.
6. Run ESLint on changed files.
7. Run `npx vite build`.
8. Report pre-existing protected-component errors without modifying those components unless authorized.
9. Treat SignalR/Rolldown annotation and bundle-size messages as non-blocking warnings when build succeeds.
10. Summarize changed files and verification results.

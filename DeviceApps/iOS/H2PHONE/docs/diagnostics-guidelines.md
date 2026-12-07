# Diagnostic logging guidelines

Every new device-side feature that crosses a process boundary, calls a privileged API, changes system state, or depends on jailbreak-specific paths must ship with actionable diagnostics from its first implementation. Do not return only the final error string.

## Required behavior

- Record each significant phase in execution order with `[INFO]`, `[PASS]`, or `[FAIL]`.
- Include the selected implementation path, such as XPC user/system domain, CLI fallback, RootHide prefix, executable path, daemon UID/EUID, interface and non-secret endpoint.
- Log the exact command or operation that failed, its spawn result, exit code, signal, and captured stdout/stderr when available.
- Keep the short user-facing error separate from the full technical trace.
- During a diagnostic build, expose the trace in the relevant UI and provide a `Sao chép log` action so an on-device failure can be reported without Terminal access.
- Preserve logs long enough to inspect a failed operation; clear them only when a new operation explicitly starts.
- Never log passwords, tokens, Keychain values, cookies, private keys, authorization headers, or complete credential-bearing proxy URLs. State only whether authentication is present.
- Cleanup and rollback operations must also be logged, especially after partial system changes.
- Diagnostic code must not silently convert a failure into success. A successful reply is allowed only after all required setup phases pass.

## Recommended phase order

1. Validate and save input.
2. Report the client-side transport attempt.
3. Report daemon identity and selected jailbreak/root path.
4. Discover dependencies and current system state.
5. Perform each mutation individually and log its result.
6. Start the runtime engine and confirm it remains active.
7. On failure, roll back completed mutations and log the rollback.

Production builds intentionally hide the verbose `PASS/FAIL/INFO` list and copy button after a feature is stable. If a future issue is difficult to diagnose, temporarily restore the phase trace and copy action using Git history, collect the on-device report, fix the issue, and remove the verbose UI again before the finished release.

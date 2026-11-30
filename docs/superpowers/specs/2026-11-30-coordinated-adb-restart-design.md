# Coordinated ADB Restart Design

## Intent

Recover an `unauthorized` Android device without interrupting active workflow nodes on every other device. ADB is shared, so a server restart must happen only at a coordinated boundary.

## Behavior

- The device monitor detects a transition into an `unauthorized` state and requests one restart.
- A pending restart prevents workflow-cycle devices from starting their next cycle. Each device finishes its current cycle and then waits at the shared barrier.
- Workflows that finish instead of reaching the barrier no longer count as active participants.
- When every captured participant is waiting or finished, restart ADB once, confirm `adb devices` responds, and release every waiting workflow.
- If a participant never reaches the barrier, restart after a two-minute maximum wait so recovery cannot remain pending forever.
- Repeated monitor polls for the same continuously unauthorized state do not schedule repeated restarts. A new restart can be requested only after the unauthorized state clears and later returns.
- Cancellation remains responsive while a workflow waits at the barrier.

## Non-goals

- Do not stop a workflow node midway under normal conditions.
- Do not power-cycle BOX P30 ports.
- Do not make BOX P30 connectivity a dependency of ADB recovery.

## Approach

A singleton coordinator owns the pending generation, participant snapshot, barrier arrivals, timeout, and restart completion task. `DeviceStatusMonitorService` supplies the unauthorized edge; `WorkflowService` joins the barrier only between completed workflow cycles. An injected ADB server controller performs the global restart and is replaceable in tests.


# AC1000F Network Error Watchdog Design

## Goal

Add a dedicated workflow node that detects a configured Android UI element representing a network failure. Each detection fails and immediately restarts the current workflow cycle; the third consecutive detection for the same device requests a safe normal reboot of the shared FPT AC1000F modem.

## User-visible workflow behavior

The workflow palette gains a node named `Kiểm tra lỗi mạng`. Its selector fields match the existing `click_element` node: `by`, `value`, `timeoutSeconds`, `autoScroll`, and `maxScrollAttempts`. A typical configuration is `by = text`, `value = Thử lại`.

The node never taps the matched element.

- If the configured element is absent, the node succeeds, clears that device's consecutive network-error count, and the workflow continues to the next node.
- If the configured element is present, the node records one network error, fails the current workflow run, releases its quota reservation through the existing failure path, and requests an immediate new `workflow_cycle` iteration.
- On the third consecutive match for the same device, the node also requests a modem reboot. The third iteration remains an error; a successful reboot does not convert it into a successful workflow iteration.
- The detection threshold is fixed at three. Existing general workflow-cycle error settings remain independent and unchanged.

The counter is keyed by device ID and owned by a singleton watchdog so it survives the per-iteration variable dictionary being recreated. A clean check resets only that device's counter. A reboot request from one device does not merge the counters of other devices.

## Component boundaries

### Core workflow contract

`H2PHONE.Core` defines a small modem-reboot abstraction and the structured outcome values used by workflow execution. The workflow layer depends only on this abstraction and has no dependency on the ASP.NET Server project.

The node executor parses a dedicated `NetworkErrorCheckConfig`, reuses `WorkflowElementHelper.FindElementAsync`, and delegates match accounting to a singleton network-error watchdog. The watchdog returns whether the current match reached the reboot threshold and invokes the modem abstraction when required.

The existing `restartWorkflowCycle` mechanism is used to stop the failed child workflow and immediately start the next cycle. A distinct exception/message identifies an intentional network-error match in logs and status updates.

### Server modem implementation

`H2PHONE.Server` implements the modem abstraction as `Ac1000FModemRebootService`. It owns its `HttpClientHandler`, `CookieContainer`, session authentication, reboot lock, and cooldown state.

The modem constants are private fields in the service, following the existing Telegram service pattern:

- Base URL: `http://192.168.1.2`
- Username: `admin`
- Password: the user-supplied private constant

These values are not placed in `appsettings.json`. Username, password, login cookies, and password-bearing request details must never be written to logs, exceptions, status messages, or return values.

`Program.cs` registers the concrete singleton as the Core modem-reboot abstraction and registers the singleton network-error watchdog/node dependencies.

## AC1000F authentication and reboot protocol

For a new or expired session, the service performs this exact sequence:

1. `GET /cgi-bin/tools_system.asp`. HTTP 401 is expected when unauthenticated. Preserve the `SESSIONID` cookie returned by the modem.
2. Add `uid=admin` and `psw=<private password>` to the same `CookieContainer`; preserve `SESSIONID`.
3. `GET /cgi-bin/requestFromLoginPage`. Authentication is accepted only for HTTP 200 with a body containing `top.location.replace("/cgi-bin/index.asp");`.
4. `GET /cgi-bin/tools_system.asp`. Verification is accepted only for HTTP 200 with a body containing `Click "Reboot" to restart system with current settings`.
5. `POST /cgi-bin/tools_system.asp` as `application/x-www-form-urlencoded` with exactly:

   ```text
   testFlag=0
   rebootFlag0=1
   restoreFlag0=1
   rebootFlag1=0
   restoreFlag1=2
   rebootFlag2=0
   restoreFlag2=4
   ```

`rebootFlag1` and `rebootFlag2` are always zero. No API permits callers to override this payload.

Any HTTP 401 during an authenticated operation invalidates the local cookie/session state, reacquires `SESSIONID`, authenticates again, and retries the interrupted operation once. A second authentication failure returns `AuthenticationFailed` rather than looping indefinitely.

## Concurrency, cooldown, and result handling

`RebootAsync` returns one of these structured results:

- `Success`
- `AuthenticationFailed`
- `ModemUnavailable`
- `AlreadyRebooting`
- `CooldownActive`

A non-blocking `SemaphoreSlim` acquisition prevents concurrent reboot requests. A caller that cannot acquire it returns `AlreadyRebooting` immediately. A process-wide cooldown is checked inside the lock. The initial cooldown is five minutes and begins when a reboot command is considered successfully submitted.

Normal success is an accepted successful HTTP reboot response. Because the modem can close the connection while restarting, an `HttpRequestException`, connection reset, premature EOF, or task cancellation caused by the HTTP transport immediately after the reboot POST is also treated as `Success`. Cancellation requested by the workflow caller before or during the operation remains cancellation and is not converted to success.

Authentication/verification rejection maps to `AuthenticationFailed`. Connection and timeout failures before the reboot POST maps to `ModemUnavailable`. Exceptions returned to callers contain no credentials or cookies.

If the third match receives `AlreadyRebooting` or `CooldownActive`, the workflow iteration still fails and restarts, but the watchdog resets that device's three-match window because a reboot is already active or was recently submitted. If it receives `AuthenticationFailed` or `ModemUnavailable`, the device counter remains at the threshold so the next detected error may retry the reboot while the service lock/cooldown prevents storms.

## Testing

A new .NET 8 test project will cover the modem service with a controllable HTTP handler/server boundary and the workflow/watchdog logic independently.

Required modem tests:

- expected initial 401 captures `SESSIONID` and sends the login and verification sequence;
- successful login requires both firmware body markers;
- POST uses the exact safe form payload and never enables either reset flag;
- an authenticated 401 reacquires a session and retries once;
- concurrent calls return `AlreadyRebooting`;
- calls inside the cooldown return `CooldownActive`;
- connection loss immediately after the reboot POST returns `Success`;
- equivalent failures before POST return `ModemUnavailable`;
- results and observable logs do not expose credentials or password cookies.

Required workflow tests:

- an absent element succeeds and resets the device counter;
- the first and second matches fail and request an immediate cycle restart without rebooting;
- the third consecutive match calls `RebootAsync` exactly once and still fails the iteration;
- counters are isolated between device IDs;
- a successful absence between matches resets the sequence;
- existing `click_element` behavior is unchanged.

The web build and lint run after the node type, palette option, default configuration, node card metadata, and responsive configuration panel are updated.

## Non-goals

- No public/manual modem reboot API endpoint.
- No factory reset or partial reset capability.
- No modem credentials in workflow JSON, browser state, application configuration, logs, or API responses.
- No changes to the existing generic `click_element` node.

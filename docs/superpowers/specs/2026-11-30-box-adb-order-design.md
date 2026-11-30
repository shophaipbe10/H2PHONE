# BOX ADB Order Design

Keep the existing fixed BOX port number (`01`–`20`) and add a separate `STT ADB` column. Active BOX channels receive ADB ordinals in ascending channel order; channels without a corresponding active ADB entry display `—`. Only the ordinal is exposed in the UI, not the serial.

The mapping is automatic and non-disruptive: it does not power-cycle ports. It combines BOX board-presence data with the current order returned by ADB. This avoids changing device state, with the explicit constraint that ADB does not expose a reliable BOX physical-port identity on Windows.

## Approaches

- Selected: pair active BOX channels and active ADB entries by their respective order. Fast and non-disruptive.
- Rejected: power-cycle every BOX channel to discover its serial. More exact but interrupts connected phones.
- Rejected: manual serial-to-port binding. The requested behavior is automatic and serials must not be shown.

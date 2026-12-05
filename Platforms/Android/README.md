# Android platform

- `Core/` contains Android-specific device models, ADB/Appium/scrcpy integration, workflows, and persistence used by the host.

Assembly and namespace identity is `H2.Android.Core`. Android host logic is intentionally separate from iOS Core so either platform can evolve or be extracted without carrying the other platform's dependencies.


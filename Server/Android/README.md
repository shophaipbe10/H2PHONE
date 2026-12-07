# Android backend

This directory contains the existing Android device models, ADB/Appium/scrcpy integration, workflows, persistence, provider configuration, and supporting services used by `H2.Server`.

The code is compiled directly into `H2.Server.dll` and uses the namespace root `H2.Server.Android`. The initial consolidation intentionally preserves runtime behavior and service boundaries; further separation of shared workflow/database logic requires a separate reviewed refactor.

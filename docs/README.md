# Documentation index

This directory owns documentation that applies to the whole H2PHONE monorepo.

## Current documentation

- [Repository overview](../README.md): active architecture, repository structure, naming conventions, and build commands.
- [Android backend](../Server/Android/README.md): Android code compiled into H2.Server.
- [iOS PC service](../Server/iOS/README.md): Python AirPlay and WDA service.
- [iOS device applications](../DeviceApps/iOS/README.md): native packages installed on jailbroken devices.
- [iOS device documentation](../DeviceApps/iOS/H2PHONE/docs/README.md): native app, tweak, helper, packaging, and operational notes.

## Historical records

`superpowers/specs` and `superpowers/plans` contain dated design records and implementation plans. They describe the repository at the time they were written and may contain old names or paths. Keep them unchanged as historical evidence; use the current README files for the active structure.

## Placement rules

- Put cross-platform decisions here.
- Put platform-specific details beside that platform.
- Put deployment and operational instructions beside the deployable component.
- Do not duplicate the same instructions across multiple README files; link to the owning document instead.


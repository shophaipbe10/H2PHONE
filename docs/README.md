# Documentation index

This directory owns documentation that applies to the whole H2PHONE monorepo.

## Current documentation

- [Repository overview](../README.md): active architecture, repository structure, naming conventions, and build commands.
- [Platforms](../Platforms/README.md): platform-layer responsibilities.
- [Android platform](../Platforms/Android/README.md): Android project boundary.
- [iOS platform](../Platforms/iOS/README.md): host-side and device-side iOS boundary.
- [iOS device documentation](../Platforms/iOS/Device/docs/README.md): native app, tweak, helper, packaging, and operational notes.

## Historical records

`superpowers/specs` and `superpowers/plans` contain dated design records and implementation plans. They describe the repository at the time they were written and may contain old names or paths. Keep them unchanged as historical evidence; use the current README files for the active structure.

## Placement rules

- Put cross-platform decisions here.
- Put platform-specific details beside that platform.
- Put deployment and operational instructions beside the deployable component.
- Do not duplicate the same instructions across multiple README files; link to the owning document instead.


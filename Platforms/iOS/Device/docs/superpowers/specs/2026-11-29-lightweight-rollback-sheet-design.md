# Lightweight Rollback Sheet Design

## Intent

Replace the current large, visually heavy rollback confirmation with a compact modern bottom sheet that opens quickly and makes the action easy to understand.

## Goals

- Present the selected profile name, model, iOS version, and creation time at a glance.
- Use a medium-height bottom sheet by default, with a large accessibility fallback for short screens and larger text sizes.
- Keep the warning about rollback availability concise and visible.
- Provide clear Cancel and Roll Back actions without a blurred sticky footer.
- Avoid rendering backup application rows inside the confirmation sheet.

## Non-goals

- Do not change profile storage, profile generation, Change, or tweak runtime behavior.
- Do not implement application-data restoration in this UI task.
- Do not redesign the profile history screen.

## Approaches

- Selected: compact branded bottom sheet. It keeps H2PHONE's visual language while removing the large scroll view, backup list, and material footer responsible for unnecessary rendering work.
- Rejected: native confirmation dialog. It is lighter but cannot show the useful profile summary cleanly.
- Rejected: full detail screen. It adds navigation and complexity for a single confirmation action.

## Interaction

- Tapping an inactive profile opens the sheet at the medium detent and allows expansion when more vertical space is needed.
- The sheet shows a rollback icon, profile summary, and one availability warning.
- Cancel dismisses immediately.
- Roll Back remains visibly unavailable until the restore service is implemented, with explanatory copy beside it instead of a confusing large disabled workflow.

## Performance constraints

- No `ScrollView`, backup-app `ForEach`, `safeAreaInset`, or `.ultraThinMaterial` in `RollbackSheet`.
- Use only static text, system icons, and lightweight shapes.

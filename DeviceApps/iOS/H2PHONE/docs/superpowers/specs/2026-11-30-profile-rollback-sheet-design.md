# Profile Rollback Confirmation Design

## Intent

Use the same lightweight native alert style as profile deletion while preserving the existing transactional backup and restore flow.

## Design

- Present a native SwiftUI alert titled `Quay lại Profile?`.
- Summarize the target profile name, device, and iOS version in the message.
- Use `Backup & quay lại` and a cancel-role `Hủy` action.
- Dismiss the alert before starting restore so the existing root loading overlay remains visible.

## Constraints

- SwiftUI native and iOS 16 compatible.
- No changes to backup, restore, activation, or profile models.
- Do not retain a custom rollback sheet.

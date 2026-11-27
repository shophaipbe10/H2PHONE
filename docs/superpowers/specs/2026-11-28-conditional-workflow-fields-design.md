# Conditional Workflow Fields Design

## Intent

Require the dependent workflow selection only while its controlling checkbox is enabled, so users cannot save an enabled feature without the configuration it needs.

## Behavior

- When `Chạy tiếp sang ngày mới` is enabled, show `Workflow chạy tiếp` and require a value.
- When it is disabled, keep the field unmounted and therefore exclude it from validation.
- When `Kích hoạt luồng con theo bước` is enabled, show `Chỉ áp dụng cho tên lượt` and require a value.
- When it is disabled, keep the field unmounted and therefore exclude it from validation.
- Preserve existing form values, payloads, and backend behavior.

## Approach

Use the existing conditional rendering and add the standard `required` prop directly to each dependent `FloatingField`. This follows the form's established validation pattern and avoids duplicating conditional validation logic.


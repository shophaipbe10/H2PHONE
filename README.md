# H2iOS WDA build

Build-only branch for H2iOS Agent. The application source is maintained in [haivippow/H2iOS-Rust](https://github.com/haivippow/H2iOS-Rust/tree/dev).

- Native source, build/signing instructions and limitations: [backend/wda](backend/wda/README.md).
- GitHub Actions: **Build H2iOS WDA** creates `H2iOS-WDA-unsigned.ipa` and a provenance manifest.
- An unsigned IPA must be signed with a valid development certificate/profile before installation.
- This fork does **not** hide the iOS/XCTest Automation Running indicator.

This branch contains only the WDA build package. Existing application branches are maintained separately.

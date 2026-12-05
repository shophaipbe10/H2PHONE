# Platforms

`Platforms` contains host-side logic that differs by device operating system and, where required, code deployed directly to that platform.

```text
Platforms/
├── Android/
│   └── Core/
└── iOS/
    ├── Core/
    └── Device/
```

The folder is named `Platforms`, not `Platforms-Core`, because it contains more than Core projects: the iOS `Device` subtree is a native deployable package.

Platform implementations may expose services to `Server`, but `Server` remains the API and orchestration boundary. Avoid direct Android-to-iOS dependencies.


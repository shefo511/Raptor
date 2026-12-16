# Raptor — Roadmap

This roadmap tracks agreed project scope. A placeholder is not an implemented feature.

## Foundation

| Item | Status | Notes |
|---|---|---|
| Windows 11 desktop shell | Runtime-verified | Windows x64 CI startup smoke test passed. |
| Sidebar navigation | Implemented | Overview, four feature placeholders, Settings, About; home feature cards navigate to their corresponding pages. |
| Appearance preferences | Implemented in code | Light/Dark, six accent palettes, explicit Apply, local persistence. |
| Settings categories | Implemented in code | Dedicated Appearance and Updates sections. |
| Typography and motion | Implemented in code; CI pending | Segoe UI Variable fonts, page-entry and hover transitions. |
| Windows x64 build | Verified | Self-contained publish and startup smoke tests pass in CI. |
| In-app update mechanism | Implemented; end-to-end validation pending | Updates category uses Velopack. |

## Feature slots

| Slot | Status | Scope |
|---|---|---|
| Feature 1 — Storage Hunter | v0.2.3 published | C: storage analysis; expandable personal-folder backup previews; Backup, Options and Clean tabs; expandable cleanup categories with Select All; C:-only Recycle Bin cleanup; Hibernate control; administrator-required app launch; service-aware Windows Update download cache cleanup. Pagefile/Swapfile are surfaced in Options with a safe Windows-managed configuration action; they are never directly deleted. Windows.old, Restore Points, Component Store and Reserved Storage remain review-only. |
| Feature 2 | Placeholder | Not yet defined |
| Feature 3 | Placeholder | Not yet defined |
| Feature 4 | Placeholder | Not yet defined |

## Product principles

- Target Windows 11 desktop.
- Focus on unnecessary built-in Windows components and defaults.
- Do not target user-installed third-party applications by default.
- Prefer reversible actions, clear explanations, safe defaults, and explicit confirmation.
- Keep the app lightweight and the interface coherent.
- Define a feature's purpose, behavior, risks, and UI before implementation.

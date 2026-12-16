# Raptor — Roadmap

This roadmap tracks agreed project scope. A feature must not be treated as implemented merely because a placeholder page exists.

## Foundation

| Item | Status | Notes |
|---|---|---|
| Repository and solution structure | Done | Initial structure exists on `main`. |
| Windows 11 desktop shell | Runtime-verified | Windows x64 CI startup smoke test passed on Build #63. |
| Sidebar navigation | Implemented; startup path verified | Overview, four feature placeholders, Settings, About. |
| Apple-inspired Liquid Glass appearance system | Implemented in code; CI verification pending | Light/Dark modes, six accent palettes, persisted preferences, theme-aware text and translucent surfaces. |
| Windows x64 build | Done | Build #63 completed restore and self-contained publish successfully. |
| Verified CI artifact | Done | Installer and update packages were uploaded as artifact `Raptor-Windows-x64-Installer-and-Updates`. |
| Windows runtime launch test | Done | The published EXE remained running through the 12-second Windows CI smoke test. |
| User-friendly distribution package | Published | Custom Inno Setup installer is available in GitHub Release `v0.1.1`. |
| In-app update mechanism | Implemented in code; end-to-end validation pending | About page uses Velopack; v0.1.2 is being prepared as a delta-capable update from v0.1.1. |

## Feature slots

The numbered slots are placeholders, not finalized feature definitions. Define each feature in its own planning conversation before implementation.

| Slot | Status | Scope |
|---|---|---|
| Feature 1 | Placeholder | Not yet defined |
| Feature 2 | Placeholder | Not yet defined |
| Feature 3 | Placeholder | Not yet defined |
| Feature 4 | Placeholder | Not yet defined |

## Product principles

- Target Windows 11 desktop.
- Focus on unnecessary components and defaults included with Windows.
- Do not target user-installed third-party applications by default.
- Prefer reversible actions, clear explanations, safe defaults, and explicit confirmation for consequential changes.
- Keep the app lightweight and the interface coherent.
- Do not implement a feature until its purpose, behavior, risks, and UI have been agreed.

## How to update this roadmap

- Change a status only when supported by committed code or verified build/test evidence.
- Add a short note when a feature is renamed, split, deferred, or descoped.
- Record completed work in `CHANGELOG.md`.
- Keep detailed implementation decisions in the relevant feature conversation and, when durable, in repository documentation.

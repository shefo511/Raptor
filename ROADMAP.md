# Raptor — Roadmap

This roadmap tracks agreed project scope. A feature must not be treated as implemented merely because a placeholder page exists.

## Foundation

| Item | Status | Notes |
|---|---|---|
| Repository and solution structure | Done | Initial structure exists on `main`. |
| Windows 11 desktop shell | Runtime-verified | Windows x64 CI startup smoke test passed on Build #58. |
| Sidebar navigation | Implemented; startup path verified | Overview, four feature placeholders, Settings, About. |
| Liquid / glass-inspired visual language | Initial implementation | The shell starts successfully; visual review on a real Windows desktop remains useful. |
| Windows x64 build | Done | Build #58 completed restore and self-contained publish successfully. |
| Verified CI artifact | Done | Installer and update packages were uploaded as artifact `Raptor-Windows-x64-Installer-and-Updates`; not yet a public release. |
| Windows runtime launch test | Done | The published EXE remained running through the 12-second Windows CI smoke test. |
| User-friendly distribution package | Built in CI; release pending | Custom Inno Setup installer compiled successfully; publish to GitHub Release after merge to `main`. |
| In-app update mechanism | Implemented in code; end-to-end validation pending | About page uses Velopack; verify against the first public release and a later update. |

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

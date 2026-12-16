# Raptor — Roadmap

This roadmap tracks agreed project scope. A feature must not be treated as implemented merely because a placeholder page exists.

## Foundation

| Item | Status | Notes |
|---|---|---|
| Repository and solution structure | Done | Initial structure exists on `main`. |
| Windows 11 desktop shell | In progress | Initial WinUI 3 shell is committed; build is not yet verified. |
| Sidebar navigation | Implemented in source; build unverified | Overview, four feature placeholders, Settings, About. |
| Liquid / glass-inspired visual language | Initial implementation; build unverified | Mica and translucent surfaces are present in the foundation. |
| Windows x64 build | Blocked | Latest recorded Actions run failed in XAML compilation. |
| Verified downloadable artifact | Not started | Artifact upload has not completed successfully. |
| In-app update mechanism | Not started | Future work; no updater exists yet. |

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

# Changelog

All notable repository changes are recorded here. This project is in its foundation-release stage.

## Unreleased — UI foundation

### Added
- Rebuilt the application shell with an Apple-inspired Liquid Glass visual language and Windows Settings-style navigation.
- Added Light and Dark appearance modes with theme-aware foreground, secondary text, surfaces, borders, and navigation colors.
- Added six coordinated accent palettes: Frost, Ocean, Violet, Rose, Mint, and Graphite.
- Added local persistence for appearance preferences.

### Changed
- Redesigned the Overview, Settings, and placeholder pages to use shared theme resources and translucent surfaces.
- Added a dedicated Appearance settings page; feature placeholders remain non-functional by design.
- Prepared application version 0.1.2 for the in-app update path. CI verification and release publication are pending.

## v0.1.1 — 2026-12-16

### Fixed
- Enabled Windows App SDK MSIX tooling for the unpackaged, self-contained WinUI 3 deployment. This resolves the published-app startup failure caused by `EnableMsixTooling=false`.
- Replaced unsupported `StackPanel.Padding` markup with a padded `Border` in the placeholder page.

### Changed
- Restored the functional WinUI control resources, navigation shell, and Velopack-aware application entry point.
- Authenticated the Velopack previous-release download with the GitHub Actions token to avoid unauthenticated GitHub API rate limits.

### Verified
- Build Raptor #63 completed successfully: restore, Windows x64 self-contained publish, startup smoke test, Velopack package generation, GitHub release publication, custom Inno Setup installer compilation and upload.
- The published EXE remained running for the 12-second Windows CI startup validation.
- Published GitHub Release `v0.1.1` with `Raptor-Setup.exe`, full and delta Velopack packages, portable ZIP, and update feed.

### Notes
- No Windows debloating actions are implemented yet.
- The in-app updater is present in code; its installed-app update cycle still needs end-to-end validation on a later release.

# Changelog

All notable repository changes are recorded here.

## Unreleased — Settings and visual refinement

### Added
- Settings categories for Appearance and Updates.
- Explicit Apply action for appearance preferences.
- Windows 11 variable-font typography using Segoe UI Variable Text and Display.
- Short page-entry transitions and event-driven feature-card hover animations.

### Changed
- Moved update checking and installation into the dedicated Updates category.
- Removed decorative design-description copy from Settings.
- Refined typography and spacing for common desktop resolutions.
- Prepared version 0.1.3 for delta-capable in-app updates.

### Performance
- Animations are short and event-driven; no continuous background animation or GPU-heavy blur loop was added.

## v0.1.2 — 2026-12-16

### Added
- Light and Dark appearance modes, six accent palettes, and local preference persistence.
- Redesigned application shell with a Settings-inspired navigation structure.

### Verified
- Build #72 succeeded, including self-contained publish, startup smoke test, Velopack packages, update feed, custom installer, and artifact upload.
- Published GitHub Release v0.1.2 with setup installer, full/delta packages, portable ZIP, and update feed.

## v0.1.1 — 2026-12-16

### Fixed
- Enabled Windows App SDK MSIX tooling for the unpackaged, self-contained WinUI 3 deployment.
- Replaced unsupported StackPanel.Padding markup with a padded Border.

### Verified
- Build #63 succeeded, including Windows x64 publish, startup smoke test, Velopack package generation, and custom installer.
- Published GitHub Release v0.1.1.

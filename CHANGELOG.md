# Changelog

All notable repository changes are recorded here.

## Unreleased — Storage Hunter (v0.2.0)\n\n### Added\n- Storage Hunter page replacing Feature 1 placeholder.\n- C: analysis for personal folders, temporary files, selected caches, Windows Update download cache, and system storage files.\n- Copy-only personal-folder backup to another local partition or removable drive under `RAPTOR_Storage_BackUP`, with SHA-256 verification and no automatic deletion of originals.\n- Safe temporary/cache cleanup with explicit confirmation and locked-file skipping.\n- Hibernate enable/disable control using `powercfg`, with per-action elevation and Fast Startup warning.\n- Analysis-only reporting for Pagefile, Swapfile and Windows.old.
- Recycle Bin size reporting and a dedicated permanently-empty action with explicit confirmation.
- Restore Points, Component Store and Reserved Storage remain protected from direct deletion.\n\n### Safety\n- Backup excludes shortcut files and reparse points, checks destination capacity, and never overwrites conflicting backup files.\n- System-managed files are not deleted by the cleaner.\n- GitHub Actions Build #87 passed: restore, Windows x64 publish, startup smoke test, Velopack packaging, custom installer compilation and artifact upload.
- Manual validation of real-drive backup/cleanup and UAC interactions remains pending.\n\n## Unreleased — Settings and visual refinement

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

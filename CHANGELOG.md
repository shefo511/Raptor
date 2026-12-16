# Changelog

All notable repository changes are recorded here.

## v0.2.4 — Privileged cleanup foundation and Storage Hunter polish

### Added
- Added a dedicated LocalSystem Windows service for narrowly allowlisted privileged operations, exposed only through an administrator-restricted named pipe.
- Added an explicit second-pass SYSTEM retry for the current user's temporary folder and Windows Temp. The service resolves the caller's profile from its SID and does not accept arbitrary paths or commands.
- The SYSTEM retry is offered only when the normal cleanup pass identifies an access-denied failure. It is opt-in and does not take ownership, rewrite ACLs, force-unlock files, or remove files that remain in use.

### Added
- Added an explicit, confirmation-gated option to disable configured paging files through the LocalSystem service. Windows applies the configuration at restart; active `pagefile.sys` is never deleted while running. `swapfile.sys` remains under Windows control.

### Fixed
- Cleanup no longer emits a redundant parent-directory "not empty" failure after a child file has already been reported as inaccessible.
- Improved temporary cleanup reporting by keeping the initial pass and SYSTEM retry results separate.

### UI and compatibility
- Declared Per-Monitor V2 DPI awareness and enabled layout rounding to reduce fractional-scaling blur.
- Increased small Storage Hunter text sizes for clearer reading.
- The elevated app bootstraps the service into Program Files, refreshes its protected binary when the bundled service changes, and removes it through the Velopack uninstall hook.

### Verification
- CI build and startup smoke test are required before this change is considered ready.
- SYSTEM cleanup and installer/service lifecycle still require manual Windows 11 testing.
- Current SYSTEM retry scope is intentionally limited to User Temp and Windows Temp; other cache types continue through their existing cleaners.

## v0.2.3 — Storage Hunter cleanup reliability and virtual memory options

### Fixed
- Temporary/cache cleanup clears read-only attributes where appropriate, retries transient I/O failures, and reports skipped paths with concrete Windows error messages instead of silently swallowing all failures.
- Reparse points are skipped rather than deleted or traversed during cleanup.
- Cleanup reports actual bytes removed and examples of files that remain locked, protected, or inaccessible.

### Added
- Pagefile.sys and Swapfile.sys appear in Options with their current sizes and Windows virtual-memory management mode.
- Added a safe action to restore Windows automatic pagefile management. This does not attempt to delete active paging files; a Windows restart may be required.

### Safety
- No forced unlock, ownership takeover, ACL weakening, or direct deletion of pagefile.sys / swapfile.sys.
- Windows-managed virtual-memory files remain under Windows control.

### Verification
- Windows x64 build, startup smoke test, Velopack packaging, custom installer and release publication passed (Build #134).
- Actual cleanup behavior still requires Windows 11 runtime testing.


## v0.2.2 — Storage Hunter elevated cleanup

### Added
- Raptor now requests Windows administrator approval at every launch, so administrative tools run with an elevated token instead of relying on per-action elevation.
- Windows Update download cache is now a selectable Clean item.
- Windows Update cache cleanup temporarily stops only the required update services, clears downloaded payloads only, and restores services that were running before cleanup.
- Cleanup remains scoped to explicitly listed cache locations; locked files remain skipped and are not forcibly unlocked.

### Safety
- Pagefile.sys and Swapfile.sys remain analysis-only; they are Windows-managed virtual-memory files and must not be deleted directly.
- Windows.old and recovery/component-store data are not force-deleted.
- Elevation does not bypass file locks or TrustedInstaller protections; protected content is skipped rather than taking ownership or changing ACLs.
- Existing backup behavior remains copy-only and SHA-256 verified.

### Verification
- Windows x64 CI build, startup smoke test, packaging and release publication are pending.
- Manual Windows 11 UAC, Windows Update cache, temporary-file and backup testing remains required.


## v0.2.1 — Storage Hunter UI refresh

### Changed
- Reorganized Storage Hunter into dedicated Backup, Options, and Clean tabs.
- Personal folders now appear as one expandable row each; files are shown only inside their parent folder preview.
- Cleanup locations are grouped into expandable categories with a Select All control.
- Recycle Bin size reporting and emptying are scoped to C: only.
- Home workspace feature cards are clickable and navigate to their corresponding pages.
- Replaced the Storage Hunter feature icon with a drive/SSD-style icon.
- Folder previews exclude Windows shortcut files and reparse points.

### Safety
- Personal backup remains copy-only with SHA-256 verification; source files are never deleted.
- Recycle Bin is permanently emptied only when selected and confirmed.
- Locked/protected temporary files are skipped.
- Pagefile, Swapfile, Windows.old, Restore Points, Component Store and Reserved Storage remain analysis-only.

### Verification
- Windows x64 CI build and startup smoke test passed.
- Manual Windows 11 interaction testing is still required.

## v0.2.0 — 2026-12-16

### Added
- Storage Hunter C: storage analysis.
- Copy-only personal-folder backup to another partition with SHA-256 verification.
- Safe temporary/cache cleanup with explicit confirmation.
- Hibernate enable/disable control with Fast Startup warning.
- Recycle Bin reporting and confirmed empty action.
- Windows.old size reporting and large personal file discovery.

### Verified
- Published GitHub Release v0.2.0 with setup installer, Velopack packages, portable ZIP and update feed.
- Windows x64 CI build and startup smoke test passed.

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

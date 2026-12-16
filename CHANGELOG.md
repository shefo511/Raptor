# Changelog

All notable repository changes are recorded here. This project is in its pre-release foundation stage.

## Unreleased

### Added
- Added `PROJECT_STATE.md` as the current project handoff and source-of-truth summary.
- Added `ROADMAP.md` to track the foundation and feature slots.
- Added this `CHANGELOG.md` to record meaningful project changes.

### Changed
- Updated Windows App SDK to stable 1.8.12.
- Removed temporary XAML compiler diagnostic steps after isolating and fixing the build issues.

### Verified
- First successful Windows x64 self-contained publish completed in GitHub Actions run #15.
- Uploaded the `Raptor-Windows-x64` CI artifact (approximately 87 MB).

### Notes
- The successful CI publish verifies compilation and packaging output, not runtime launch or installation on a user's PC.
- No Windows debloating feature or in-app updater is implemented yet.

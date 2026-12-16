# Changelog

All notable repository changes are recorded here. This project is in its pre-release foundation stage.

## Unreleased

### Changed
- Enabled Windows App SDK MSIX tooling for the unpackaged, self-contained WinUI 3 deployment. This resolves the published-app startup failure caused by `EnableMsixTooling=false`.
- Restored the functional WinUI control resources, navigation shell, and Velopack-aware application entry point.
- Replaced unsupported `StackPanel.Padding` markup with a padded `Border` in the placeholder page.
- Kept release publishing restricted to `main`; diagnostic branches can build packages without publishing releases.

### Verified
- Build Raptor #58 completed successfully: restore, Windows x64 self-contained publish, startup smoke test, Velopack package generation, and custom Inno Setup installer compilation.
- The published EXE remained running for the 12-second Windows CI startup validation.
- Uploaded CI artifact `Raptor-Windows-x64-Installer-and-Updates` (artifact ID `17021533104`, approximately 422 MiB).

### Notes
- The verified CI artifact is not a public GitHub Release. Release `v0.1.1` is pending merge to `main` and a successful main-branch release workflow.
- No Windows debloating actions are implemented yet.
- The in-app updater is present in code; its installed-app update cycle still needs end-to-end validation.

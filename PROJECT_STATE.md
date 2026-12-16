# Raptor — Project State

> Last updated: 2026-12-16  
> Source of truth: the `main` branch of this repository.

## Project identity

- **Product:** Raptor
- **Publisher:** Shefo Apps
- **Platform:** Windows 11 desktop
- **Purpose:** Help users review and manage unnecessary built-in Windows components and defaults.
- **Out of scope:** Removing or managing software the user independently installed, unless a future feature is explicitly agreed.

## Current phase

**Foundation / Windows x64 runtime startup and installer build verified.**

The initial WinUI 3 application shell now builds, publishes, and passes the Windows startup smoke test. The custom setup wizard and Velopack update packages also build in CI. No Windows debloating actions have been implemented. The verified installer is currently a CI artifact on the diagnostic PR branch; the public v0.1.1 release is pending merge to `main`. Do not describe Raptor as feature-complete.

## Root cause and deployment decision

The project is an unpackaged, self-contained WinUI 3 application. It explicitly had `EnableMsixTooling=false`, which allowed the published executable to compile but caused WinUI XAML startup to fail at runtime (Windows event exception `0xc000027b`, `Microsoft.UI.Xaml.dll`).

The verified fix is:

- `WindowsPackageType=None`
- `WindowsAppSDKSelfContained=true`
- `SelfContained=true`
- `EnableMsixTooling=true`

Keep these settings aligned. Do not turn MSIX tooling off again without reproducing and validating the deployment change on Windows.

## Technology and build configuration

- C# / .NET 8
- WinUI 3 / Windows App SDK 1.8.12
- Windows target framework: `net8.0-windows10.0.19041.0`
- Windows x64 self-contained publish, including Windows App SDK self-contained deployment
- SDK pinned by `global.json` to .NET SDK `8.0.428` (latest patch roll-forward)
- Main solution: `Raptor.sln`
- App project: `src/Raptor/Raptor.csproj`
- CI workflow: `.github/workflows/build-windows.yml`

## Current application structure

- Overview
- Feature 1 (placeholder)
- Feature 2 (placeholder)
- Feature 3 (placeholder)
- Feature 4 (placeholder)
- Settings
- About Raptor

The shell uses a sidebar layout inspired by Apple Settings, with translucent / glass-inspired surfaces. Placeholder pages are intentionally non-functional. The About page contains the Velopack update UI; the installed-app update cycle still needs end-to-end release validation.

## Build status

- Latest verified workflow run: [Build Raptor #58](https://github.com/shefo511/Raptor/actions/runs/49843610195)
- Run ID: `49843610195`
- Commit tested: `2a8c2ab6b92328cf38446329c50c0d75846dc83a`
- Result: **Succeeded**
- Restore: succeeded
- Windows x64 self-contained publish: succeeded
- Windows startup smoke test: succeeded (the app remained running for the 12-second validation window)
- Velopack package generation: succeeded
- Custom Inno Setup installer build: succeeded
- CI artifact: `Raptor-Windows-x64-Installer-and-Updates`
- Artifact ID: `17021533104`
- Artifact size: 442,691,999 bytes (approximately 422 MiB)
- Artifact retention expiry: 2027-03-16
- Branch: `fix/winui-startup-isolation`
- Pull request: [#1 — WinUI startup fix](https://github.com/shefo511/Raptor/pull/1)

The artifact contains the CI installer and update packages, but it is not a public GitHub Release. Release publishing is intentionally restricted to `main`. The next release is expected to be `v0.1.1` after the verified PR is merged and the main-branch workflow completes.

Build workflow: https://github.com/shefo511/Raptor/actions/workflows/build-windows.yml

## Next actions

1. Merge PR #1 after confirming the final branch head and successful checks.
2. Verify the main-branch workflow publishes the v0.1.1 release and custom `Raptor-Setup.exe`.
3. Verify installation and the in-app update flow on a Windows PC.
4. Continue feature planning in dedicated conversations; implement a feature only after its scope and behavior have been agreed.

## Working rules

- Treat the repository, especially this file and the commit history, as the project source of truth.
- Before changing code in a new work session, inspect the current `main` branch, recent commits, this state file, and the latest relevant Actions run.
- Do not guess file contents or overwrite changes without fetching the current version first.
- Keep changes focused; avoid unrelated refactors while fixing a build or implementing one feature.
- Never claim a build, test, artifact, release, or runtime behavior succeeded without checking its actual result.
- No destructive Windows operation is allowed without a clearly described scope, safe defaults, and explicit user approval.
- Update this file after meaningful project milestones, build-status changes, architectural decisions, or scope changes.
- Keep secrets, tokens, credentials, and personal data out of the repository and documentation.

## Conversation handoff

For a new Raptor conversation, begin by reading this file and `ROADMAP.md`, then inspect the latest commits and relevant workflow status. Confirm the current state briefly before proposing or making changes.

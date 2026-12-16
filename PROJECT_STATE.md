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

**Foundation / Windows x64 runtime startup verified; Apple-inspired appearance system committed; v0.1.2 update build pending.**

The initial WinUI 3 application shell builds and passes the Windows startup smoke test. GitHub Release `v0.1.1` remains the current published release. The Apple-inspired Liquid Glass appearance system, Light/Dark modes, six accent palettes, local preference persistence, and redesigned Settings-style shell are committed on `main`. Version `0.1.2` is configured for the next update release; its CI build and publication are pending. No Windows debloating actions have been implemented.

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

The shell uses a sidebar layout inspired by Apple Settings, with translucent / glass-inspired surfaces. Placeholder pages are intentionally non-functional. The About page contains the Velopack update UI; the installed-app update cycle still needs end-to-end validation on a user's Windows PC.

## Build and release status

- Latest verified release workflow run: [Build Raptor #63](https://github.com/shefo511/Raptor/actions/runs/49845037848)
- Latest appearance build attempt: [Build Raptor #70](https://github.com/shefo511/Raptor/actions/runs/49850326885) (in progress at the time of this update).
- Run ID: `49845037848`
- Commit tested: `a5fb19d950d99e11db2e847d26d8fa7f55c808fb`
- Result: **Succeeded**
- Restore: succeeded
- Windows x64 self-contained publish: succeeded
- Windows startup smoke test: succeeded (the app remained running for the 12-second validation window)
- Velopack package generation: succeeded
- GitHub release publication: succeeded
- Custom Inno Setup installer compilation and upload: succeeded
- Release: [Raptor 0.1.1](https://github.com/shefo511/Raptor/releases/tag/v0.1.1)
- Installer: [`Raptor-Setup.exe`](https://github.com/shefo511/Raptor/releases/download/v0.1.1/Raptor-Setup.exe) (90,537,523 bytes)
- Release also contains the Velopack full package, delta package, portable ZIP, and update feed.
- CI artifact: `Raptor-Windows-x64-Installer-and-Updates`
- Artifact ID: `17022975623`
- Artifact size: 442,691,374 bytes (approximately 422 MiB)
- Artifact retention expiry: 2027-03-16
- Fix PR: [#1 — Fix self-contained WinUI startup and restore Raptor shell](https://github.com/shefo511/Raptor/pull/1) (merged)

The release workflow now passes the GitHub Actions token to `vpk download github`, avoiding GitHub's unauthenticated API rate limit when downloading the previous release for delta generation.

Build workflow: https://github.com/shefo511/Raptor/actions/workflows/build-windows.yml

## Next actions

1. Complete CI verification of the appearance system and version `0.1.2`.
2. Confirm GitHub Release `v0.1.2` includes Velopack full/delta packages and the custom installer.
3. On a PC with `v0.1.1` installed using `Raptor-Setup.exe`, use About Raptor → Check for updates and validate the delta update.
4. Review the new Light/Dark themes visually on Windows 11; adjust any rendering issues found.
5. Continue feature planning in dedicated conversations; implement a feature only after its scope and behavior have been agreed.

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

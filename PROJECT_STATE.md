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

**Foundation / first successful Windows x64 publish achieved.**

The repository contains the initial application shell. No Windows debloating actions have been implemented. The first self-contained Windows x64 publish completed successfully and produced a GitHub Actions artifact. This verifies compilation and publishing, not runtime behavior or installation on a user's PC. Do not describe the app as release-ready.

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

The shell uses a sidebar layout inspired by Apple Settings, with Mica and translucent / glass-inspired surfaces. Placeholder pages are intentionally non-functional.

## Build status

- Latest verified workflow run: [Build Raptor #15](https://github.com/shefo511/Raptor/actions/runs/49830303521)
- Run ID: `49830303521`
- Commit tested: `5cf22be77d3889af0acfc64a8d3752faaad15456`
- Result: **Succeeded**
- Restore: succeeded
- Windows x64 self-contained publish: succeeded
- Artifact: `Raptor-Windows-x64` (approximately 87 MB)
- Artifact ID: `17016175420`
- Artifact retention expiry: 2027-03-16

The artifact is a CI build output for validation, not a polished public release or installer. Runtime launch and installation have not yet been verified.

Build workflow: https://github.com/shefo511/Raptor/actions/workflows/build-windows.yml

## Next actions

1. Keep the build workflow free of temporary diagnostic steps and verify the cleaned workflow.
2. Inspect the generated output and determine the simplest reliable distribution method for Windows users.
3. Verify the app launches on Windows before calling the foundation runtime-tested.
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

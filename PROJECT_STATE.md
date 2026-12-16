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

**Foundation / first successful build not yet achieved.**

The repository contains the initial application shell. No Windows debloating actions have been implemented. Do not describe the app as ready to install or use until a successful Windows x64 build artifact has been produced and checked.

## Technology and build configuration

- C# / .NET 8
- WinUI 3 / Windows App SDK 1.6
- Windows target framework: `net8.0-windows10.0.19041.0`
- Windows x64 self-contained publish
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

- Latest recorded workflow run: [Build Raptor #5](https://github.com/shefo511/Raptor/actions/runs/49055413751)
- Run ID: `49055413751`
- Commit tested: `08c5faac76854aed8fc350dbaefd637ddc427702`
- Result: **Failed**
- Restore step: succeeded
- Publish step: failed in the WinUI XAML compiler invocation (`XamlCompiler.exe`, reported by MSBuild as `MSB3073`, exit code 1).
- Artifact upload: skipped because publish failed.
- The exact underlying XAML compiler diagnostic has not yet been isolated. Do not assume the SDK pin fixed the build.

Build workflow: https://github.com/shefo511/Raptor/actions/workflows/build-windows.yml

## Next actions

1. Diagnose the WinUI XAML compiler failure using the project XAML files and CI logs.
2. Make the smallest targeted correction.
3. Run the Windows x64 workflow again.
4. Confirm the workflow succeeds and the `Raptor-Windows-x64` artifact exists.
5. Only then mark the foundation build as successful.
6. Start implementing features only after their scope and behavior have been agreed in their dedicated conversation.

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

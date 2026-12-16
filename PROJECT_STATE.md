# Raptor — Project State

> Last updated: 2026-12-16  
> Source of truth: main branch.

## Project identity
- Product: Raptor
- Publisher: Shefo Apps
- Platform: Windows 11 desktop
- Purpose: Help users review and manage unnecessary built-in Windows components and defaults.

## Current phase
Storage Hunter feature implementation on feature/storage-hunter; v0.2.0 Windows x64 build and runtime validation pending.

Release v0.1.2 contains the setup installer, full/delta Velopack packages, portable ZIP, and update feed. The foundation release includes categorized Settings, explicit Apply behavior, refined typography, and short event-driven UI animations. Storage Hunter is the first functional Windows-management feature under implementation.

## Deployment configuration
Keep these settings aligned for the unpackaged, self-contained WinUI 3 application:
- WindowsPackageType=None
- WindowsAppSDKSelfContained=true
- SelfContained=true
- EnableMsixTooling=true

## Technology
- C# / .NET 8
- WinUI 3 / Windows App SDK 1.8.x
- Target: net8.0-windows10.0.19041.0
- Main solution: Raptor.sln
- App project: src/Raptor/Raptor.csproj
- CI workflow: .github/workflows/build-windows.yml

## Current application structure
- Overview
- Feature 1–4 (placeholders)
- Settings: Appearance, Updates
- About Raptor

Appearance preferences are staged until Apply is pressed and then stored locally. Updates uses Velopack. Placeholder pages remain non-functional.

## Visual and performance decisions
- Use Segoe UI Variable Text and Display for clear Windows-native typography.
- Maintain contrast across Light and Dark modes.
- Use short page-entry and hover transitions, not continuous animation.
- Avoid persistent blur loops and animated backgrounds.
- Target the stated baseline of 8 GB RAM, 4 CPU cores, and 2 GB VRAM; validate on physical hardware when available.

## Build and release status
- Latest published release: https://github.com/shefo511/Raptor/releases/tag/v0.1.2
- Latest verified appearance build: https://github.com/shefo511/Raptor/actions/runs/49850811576
- Build #72 succeeded: self-contained publish, startup smoke test, Velopack packages, update feed, installer, artifact upload.
- Next target version: 0.1.3

## Working rules
- Treat the repository and current main branch as the source of truth.
- Inspect the current branch, recent commits, project state, and latest relevant Actions run before changes.
- Never overwrite changes without fetching current contents first.
- Never claim builds, tests, releases, or runtime behavior succeeded without checking.
- No destructive Windows operation without explicit approval.
- Update this file after meaningful milestones.
- Keep secrets and personal data out of the repository.

## Conversation handoff
For a new Raptor conversation, read this file and ROADMAP.md, then inspect recent commits and Actions status.

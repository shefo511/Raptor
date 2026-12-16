# Raptor — Project State

> Last updated: 2026-12-16  
> Source of truth: current feature branch until merged.

## Project identity
- Product: Raptor
- Publisher: Shefo Apps
- Platform: Windows 11 desktop
- Purpose: Help users review and manage unnecessary built-in Windows components and defaults.

## Current phase
Storage Hunter v0.2.0 extended on feature/storage-hunter; CI build and startup smoke test pending after Recycle Bin integration. Manual feature interaction validation pending.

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
- Storage Hunter (Feature 1; implementation and CI validation in progress)
- Feature 2–4 (placeholders)
- Settings: Appearance, Updates
- About Raptor

Appearance preferences are staged until Apply is pressed and then stored locally. Updates uses Velopack. Storage Hunter scans C:, copies selected personal folders to another fixed partition with SHA-256 verification, cleans selected temporary/cache locations, controls Hibernate, reports Windows.old and Recycle Bin usage, and offers a separately confirmed Recycle Bin empty action. Restore Points, Component Store and Reserved Storage remain protected/analysis-only. Remaining feature pages are placeholders.

## Visual and performance decisions
- Use Segoe UI Variable Text and Display for clear Windows-native typography.
- Maintain contrast across Light and Dark modes.
- Use short page-entry and hover transitions, not continuous animation.
- Avoid persistent blur loops and animated backgrounds.
- Target the stated baseline of 8 GB RAM, 4 CPU cores, and 2 GB VRAM; validate on physical hardware when available.

## Build and release status
- Latest published release: https://github.com/shefo511/Raptor/releases/tag/v0.1.2
- Latest verified main build before Storage Hunter: https://github.com/shefo511/Raptor/actions/runs/49854836608 (Build #76 succeeded).
- Storage Hunter branch: feature/storage-hunter; version 0.2.0.
- Successful Windows x64 build and startup smoke test: https://github.com/shefo511/Raptor/actions/runs/49873908150 (Build #84).
- Draft integration PR: https://github.com/shefo511/Raptor/pull/2.
- Artifact `Raptor-Windows-x64-Build` uploaded; manual drive backup/cleanup and UAC validation still required.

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

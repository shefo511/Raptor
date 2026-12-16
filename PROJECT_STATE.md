# Raptor — Project State

 > Last updated: 2026-12-17  
> Source of truth: main.

## Project identity
- Product: Raptor
- Publisher: Shefo Apps
- Platform: Windows 11 desktop
- Purpose: Help users review and manage unnecessary built-in Windows components and defaults.

## Current phase
Storage Hunter v0.2.3 is the latest published release. PR #6 carries v0.2.4 work: duplicate cleanup errors are removed, Access Denied in supported temporary folders can trigger a separate opt-in SYSTEM retry, and Per-Monitor V2 DPI/layout polish is included. The LocalSystem service accepts only allowlisted temporary-folder cleanup and paging-file configuration requests from elevated administrators through a restricted named pipe. It never accepts arbitrary commands or paths, takes ownership, changes ACLs, force-unlocks files, or directly deletes active system-managed files.

Virtual-memory Options now support restoring Windows automatic paging-file management or, after an explicit warning/confirmation, disabling configured paging-file entries through the SYSTEM service. Windows applies that configuration at restart; pagefile.sys is not deleted while active. swapfile.sys remains Windows-managed and may remain. CI run #143 passed app publish/startup, service publish/install/start/uninstall smoke tests, Velopack packaging, and custom installer build. Manual Windows 11 cleanup behavior and real-device DPI appearance still require user testing.
Release v0.1.2 contains the setup installer, full/delta Velopack packages, portable ZIP, and update feed. The foundation release includes categorized Settings, explicit Apply behavior, refined typography, and short event-driven UI animations. Storage Hunter v0.2.1 is published; v0.2.2 is the next elevated-cleanup release.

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
- Storage Hunter (Feature 1; v0.2.3 published; v0.2.4 in development)
- Feature 2–4 (placeholders)
- Settings: Appearance, Updates
- About Raptor

Appearance preferences are staged until Apply is pressed and then stored locally. Updates uses Velopack. Storage Hunter separates personal-folder backup, space-saving options and cleanup into tabs. Personal folders are expandable and show their contents in place; cleanup categories are expandable and support Select All. Recycle Bin operations are scoped to C: and require confirmation. Home feature cards navigate to their pages. Backup remains copy-only and SHA-256 verified. Remaining feature pages are placeholders.

## Visual and performance decisions
- Use Segoe UI Variable Text and Display for clear Windows-native typography.
- Declare Per-Monitor V2 DPI awareness and use layout rounding to reduce fractional-DPI blur.
- Maintain contrast across Light and Dark modes.
- Use short page-entry and hover transitions, not continuous animation.
- Avoid persistent blur loops and animated backgrounds.
- Target the stated baseline of 8 GB RAM, 4 CPU cores, and 2 GB VRAM; validate on physical hardware when available.

## Build and release status
- Latest published release: https://github.com/shefo511/Raptor/releases/tag/v0.2.3
- Latest verified main build before Storage Hunter: https://github.com/shefo511/Raptor/actions/runs/49854836608 (Build #76 succeeded).
- Current branch: main; latest version 0.2.3.
- Successful Windows x64 build and startup smoke test: https://github.com/shefo511/Raptor/actions/runs/49873908150 (Build #84).
- Previous Storage Hunter integration PR #2 was merged. The v0.2.1 UI refresh is being prepared on feature/storage-hunter-ui-v2.
- v0.2.2 administrator-required launch and Windows Update cache cleanup were published. v0.2.3 cleanup reliability and virtual-memory Options were merged and published after successful Windows x64 CI, startup smoke test, Velopack packaging, installer build and release publication. Real Windows 11 cleanup behavior remains to be tested on user hardware.

## Working rules
- Treat the repository and current main branch as the source of truth.
- Inspect the current branch, recent commits, project state, and latest relevant Actions run before changes.
- Never overwrite changes without fetching current contents first.
- Never claim builds, tests, releases, or runtime behavior succeeded without checking.
- No destructive Windows operation without explicit approval.
- Update this file after meaningful milestones.
- Keep secrets and personal data out of the repository.

## Privileged service architecture
- Service name: RaptorPrivilegedService; display name: Raptor Privileged Service.
- Installed by the custom setup under `{commonpf}\\Shefo Apps\\Raptor\\PrivilegedService`, outside the per-user app directory.
- Runs as LocalSystem; named pipe `Raptor.Privileged.v1` grants access only to LocalSystem and elevated Administrators.
- Current allowlist: clean the caller's profile `AppData\\Local\\Temp` or Windows `Temp`. Request contains an operation and target identifier, never an arbitrary path or shell command.
- Service binary is delivered by the custom setup. Velopack app updates do not currently update the service binary; the custom setup must be rerun when service updates are needed.
- The service's `--uninstall` command is available for administrative removal and is invoked by the app's Velopack pre-uninstall hook.

## Conversation handoff
For a new Raptor conversation, read this file and ROADMAP.md, then inspect recent commits and Actions status.

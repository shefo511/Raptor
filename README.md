# Raptor

**Raptor** is a Windows 11 desktop utility by **Shefo Apps**.

This repository starts with the v0.1 foundation: a native Windows UI shell inspired by the clarity of Apple Settings and layered translucent materials.

## Current foundation

- Windows desktop app built with C# / .NET 8 and WinUI 3.
- Sidebar navigation with Overview, placeholder feature sections, Settings, and About.
- Mica-backed window with translucent, glass-inspired surfaces.
- Placeholder sections are intentionally non-functional until each feature is designed and implemented.
- GitHub Actions builds a self-contained Windows x64 publish output.

## Build

Open the solution in Visual Studio 2022 with the Windows App SDK / WinUI workload, or run:

    dotnet restore Raptor.sln
    dotnet publish src/Raptor/Raptor.csproj -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -o publish

## Status

Foundation build — v0.1. No Windows debloating actions are implemented yet.

## Project documentation

- [Project state and handoff](PROJECT_STATE.md)
- [Roadmap](ROADMAP.md)
- [Changelog](CHANGELOG.md)

When starting a new development session, read `PROJECT_STATE.md` and `ROADMAP.md` first, then verify the latest GitHub Actions build status.

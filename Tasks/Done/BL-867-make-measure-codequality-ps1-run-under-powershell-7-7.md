---
id: BL-867
title: Make Measure-CodeQuality.ps1 run under PowerShell 7.7
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Measure-CodeQuality.ps1]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-867 — Make Measure-CodeQuality.ps1 run under PowerShell 7.7

## Goal

`pwsh -NoProfile -File Measure-CodeQuality.ps1` measures a library under PowerShell 7.7, as `powershell` does on Windows.

## Context

Reported by BL-652 and not reproduced since: under `pwsh` 7.7.1 on Windows the script stops at `Add-Type` with CS8021 (no value for RuntimeMetadataVersion, and no assembly that holds System.Object). Under Windows PowerShell 5.1 it works. `CLAUDE.md` tells users on Linux and macOS to run it with `pwsh`, so those computers may have no way to measure quality. The script compiles its report merge with `Add-Type @mergeReferences`: look at whether that list of references is right for PowerShell 7's own .NET.

## Acceptance criteria

- [x] Notes say which versions of `pwsh` fail, on Windows and on Linux.
- [x] The script gives the same result for one library under Windows PowerShell 5.1, under `pwsh` 7.7 on Windows and under `pwsh` in a Linux container.

## Notes

- 2026-12-24: reproduced under `pwsh` 7.7.1 on Windows with a class of one line and no list of references. So the fault may lie in that installation of PowerShell and not in the script: try another installation and the container before changing anything.
- 2026-12-25: the cause is the published .NET tool package of PowerShell (`dotnet tool install powershell`), not 7.7 itself and not a
  damaged installation: a fresh download is byte for byte the installed one. Its `ref` folder has 10 assemblies and no `System.Runtime.dll`;
  the portable 7.7.1 has 176. `Add-Type` always reads that file, so naming other assemblies does not help. The working directory and
  the `DOTNET*` variables make no difference.
- Versions that fail: the tool package of 7.7.1 on Windows (run). On Linux that package does not start at all (`DllNotFoundException`, run in
  the .NET SDK 11.0 image). The 7.7.0 packages for Windows and Linux lack the same file (contents read, not run). Versions that work: portable
  7.7.1 on Windows and on Linux, 7.6.11 in the .NET SDK 10.0.405 image. `mcr.microsoft.com/powershell:latest` is 7.4.2, and `Add-Type` works there.
- A second fault, on Linux in every version: no `TEMP` is set there, so the default results directory stopped the script. It now falls back to the
  system's temporary directory.
- Under the faulty package the script now stops before it runs a test, exit 1, and names the cause and what to use instead.
- Measured `Snip.Mcp.Protocol.UnitLibrary` under Windows PowerShell 5.1, portable 7.7.1 on Windows, and 7.6.11 and 7.7.1 in a Linux container: each
  100% line and branch, 58 members, 0 failing, exit 0. With an uncovered method planted in a scratch copy, each gave 98.97% line, 1 failing, exit 1.
- CI's quality jobs call `powershell`, so they use the runner's Windows PowerShell (5.1), not `pwsh`.
## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 81d679b6 915f4f76.
- 2026-12-25: Doing -> Done. The script measures under portable pwsh 7.7.1 on Windows and Linux; under the .NET tool package of 7.7, which cannot compile C#, it stops first and says so.

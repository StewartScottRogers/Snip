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
completed:
---
# BL-867 — Make Measure-CodeQuality.ps1 run under PowerShell 7.7

## Goal

`pwsh -NoProfile -File Measure-CodeQuality.ps1` measures a library under PowerShell 7.7, as `powershell` does on Windows.

## Context

Reported by BL-652 and not reproduced since: under `pwsh` 7.7.1 on Windows the script stops at `Add-Type` with CS8021 (no value for RuntimeMetadataVersion, and no assembly that holds System.Object). Under Windows PowerShell 5.1 it works. `CLAUDE.md` tells users on Linux and macOS to run it with `pwsh`, so those computers may have no way to measure quality. The script compiles its report merge with `Add-Type @mergeReferences`: look at whether that list of references is right for PowerShell 7's own .NET.

## Acceptance criteria

- [ ] Notes say which versions of `pwsh` fail, on Windows and on Linux.
- [ ] The script gives the same result for one library under Windows PowerShell 5.1, under `pwsh` 7.7 on Windows and under `pwsh` in a Linux container.

## Notes

- 2026-12-24: reproduced under `pwsh` 7.7.1 on Windows with a class of one line and no list of references. So the fault may lie in that installation of PowerShell and not in the script: try another installation and the container before changing anything.
## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 81d679b6 915f4f76.

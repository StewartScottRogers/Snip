---
id: BL-887
title: Report a name that holds NUL in snip list as eza does instead of crashing
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaStandardInputNames.cs, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Metadata.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-887 — Report a name that holds NUL in snip list as eza does instead of crashing

## Goal

`snip list` answers a name that holds NUL, or that Windows cannot hold, as the pinned eza does.

## Context

Reported by Snippy for 0.1.0-preview.2 and seen again on Windows at 7997badd: `snip find -0 -t f . shop | snip list -1` ends in `System.ArgumentException: Null character in path` from `WindowsEntryMetadataReader.Read`, exit 127. The pinned eza, given the same input with `-1` and with `-1 --stdin`, prints `"shop\\a.csv\0shop\\b.csv\0shop\\north\\may.csv\0": strings passed to WinAPI cannot contain NULs` on standard error and exits 2. Linux is not measured. eza's source is never read (ADR-0003): observe the program.

Look too at names on standard input that end in CR LF, which Windows PowerShell 5.1 writes: measure what eza does with them on Windows and do the same.

## Acceptance criteria

- [ ] A differential test compares names with NUL on standard input, alone and beside good names, on Windows and on Linux, byte for byte.
- [ ] A differential test compares names that end in CR LF on Windows.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 65b2efc6 d9d710c2 8374a2f7.

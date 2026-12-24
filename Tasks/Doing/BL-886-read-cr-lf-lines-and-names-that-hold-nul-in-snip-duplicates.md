---
id: BL-886
title: Read CR LF lines and names that hold NUL in snip duplicates without losing files or crashing
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Conformance/Duff]
requirement: none
created: 2026-12-24
completed:
---
# BL-886 — Read CR LF lines and names that hold NUL in snip duplicates without losing files or crashing

## Goal

On Windows, `snip find | snip duplicates` finds the duplicates in Windows PowerShell 5.1, and a name that holds NUL is reported in duff's form instead of ending `snip` with a stack trace.

## Context

Reported by Snippy for 0.1.0-preview.2 and seen again on Windows at 7997badd:

- Names on standard input that end in CR LF keep the CR. Each is then reported as `duff: shop\a.csv: The filename, directory name, or volume label syntax is incorrect. : '<full path>'` with exit 0, and no duplicate is found. Windows PowerShell 5.1 ends every line it pipes to a program with CR LF. The same names with LF work. duff has no Windows build, so nothing upstream decides this; Snippy asks that the CR is dropped on Windows. A CR can be part of a name on Linux and macOS and must stay there.
- `snip find -0 -t f . shop | snip duplicates` (without `-0` on the right) ends in `System.ArgumentException: Null character in path` from `DiskDuffFileSystem.ReadWindowsStatus`, exit 127. duff is written in C, where a name read with NUL in it ends at the NUL: read from its source how it would answer.

## Acceptance criteria

- [ ] Unit tests: on Windows a name line loses one CR before its LF, and at the end of the input; with `-0` and on other systems nothing is dropped.
- [ ] A test pipes names through Windows PowerShell 5.1 into `snip duplicates` and finds the cluster.
- [ ] A name that holds NUL, on standard input and as an argument through the .NET API, gives duff's answer and exit code on every platform, in unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Duff.UnitLibrary.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: dcd0f67d 3cc6fc7a 67f4c6b6 ff8c0f68.

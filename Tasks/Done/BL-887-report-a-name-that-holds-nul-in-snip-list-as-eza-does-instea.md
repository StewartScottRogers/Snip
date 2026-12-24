---
id: BL-887
title: Report a name that holds NUL in snip list as eza does instead of crashing
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/EzaCommand.cs, Original/Eza/Snip.Eza.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaFileError.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaStandardInputNames.cs, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Metadata.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs, Original/Eza/Snip.Eza.Tree.UnitTests/FileSystemDirectorySourceTests.cs, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Hosts/Api/Snip.Api.UnitTests/SnipClientListUnreadableNameTests.cs, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0388-snip-list-reports-a-name-no-file-can-have-and-refuses-names-that-are-not-utf-8.md, Documentation/Product/Upstreams/Eza.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-887 — Report a name that holds NUL in snip list as eza does instead of crashing

## Goal

`snip list` answers a name that holds NUL, or that Windows cannot hold, as the pinned eza does.

## Context

Reported by Snippy for 0.1.0-preview.2 and seen again on Windows at 7997badd: `snip find -0 -t f . shop | snip list -1` ends in `System.ArgumentException: Null character in path` from `WindowsEntryMetadataReader.Read`, exit 127. The pinned eza, given the same input with `-1` and with `-1 --stdin`, prints `"shop\\a.csv\0shop\\b.csv\0shop\\north\\may.csv\0": strings passed to WinAPI cannot contain NULs` on standard error and exits 2. Linux is not measured. eza's source is never read (ADR-0003): observe the program.

Look too at names on standard input that end in CR LF, which Windows PowerShell 5.1 writes: measure what eza does with them on Windows and do the same.

## Acceptance criteria

- [x] A differential test compares names with NUL on standard input, alone and beside good names, on Windows and on Linux, byte for byte.
- [x] A differential test compares names that end in CR LF on Windows.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- `touches` widened to the files the crash paths led to: the message, the directory reader (a name with spaces or dots after it listed another directory), the API test and the documents. No other task in Doing names them.
- Decision and measurements: ADR-0388. Follow-ups: BL-927 (`--absolute` of prefixed and network paths), BL-926 (arguments that are not UTF-8 on Linux).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 65b2efc6 d9d710c2 8374a2f7.
- 2026-12-24: Doing -> Done. snip list reports a name with NUL, an empty name, spaces and device names as eza does, on Windows and Linux; differential tests cover them and CR LF.

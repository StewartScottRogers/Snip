---
id: BL-509
title: Report an unopenable file as Python's OSError in csvgrep -f and csvpy
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-478]
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary/MatchFile.cs, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests/CsvgrepToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CsvpyFileOpening.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests/CsvpyToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/Execution/CsvsqlQueries.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution/DatabaseConnectionRunnerTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-509 — Report an unopenable file as Python's OSError in csvgrep -f and csvpy

## Goal

`snip csv csvgrep -f` and `snip csv csvpy`, given a file name the system cannot open, report it as Python does instead of ending `snip` with an unhandled .NET exception.

## Context

BL-478 fixed this for the input file every tool reads, in `PythonOpenError.From` (`Snip.Csvkit.Arguments`, `Input/`, ADR-0184). `MatchFile.ReadBytes` (csvgrep) and `CsvpyFileOpening.Open` (csvpy) hold their own older copy, which translates only a missing file, a denied one and a directory: on Windows `csvgrep -c 1 -f q*.txt data.csv` with no match throws an unhandled `IOException`. Replace both copies with `PythonOpenError.From`; `MatchFile` puts its message inside `FileType`'s `can't open` text. `CsvsqlQueries.TextOf` (`csvsql --query`) has a third copy: it does not crash, but runs the name of a query file another process holds locked as SQL, where `open(query)` raises `PermissionError`.

## Acceptance criteria

- [ ] Unit tests over a fake `OpenFile` pin the standard error and exit code of `csvgrep -f` and of `csvpy` for an `IOException` with HResult 0x8007007B (an invalid name).
- [ ] A unit test pins `PermissionError` for a `csvsql --query` file whose opening throws HResult 0x80070020 (a sharing violation), while text that is no path still runs as SQL.
- [ ] None of the three files words an `[Errno` message itself.
- [ ] Snip.Csvkit.Csvgrep.UnitLibrary, Snip.Csvkit.Csvpy.UnitLibrary and Snip.Csvkit.Csvsql.UnitLibrary meet the coverage and complexity gates.

## Notes

- `PythonOpenError.From` gives a directory on Windows `PermissionError`, or `FileNotFoundError` after a last backslash (BL-508, ADR-0304). The tests here that pin `IsADirectoryError` need an answer for each platform.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5f006c30 b5eb1d03 9ccae7db 8bc3fef6.

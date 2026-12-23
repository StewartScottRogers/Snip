---
id: BL-509
title: Report an unopenable file as Python's OSError in csvgrep -f and csvpy
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-478]
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary/MatchFile.cs, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests/CsvgrepToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CsvpyFileOpening.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests/CsvpyToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/Execution/CsvsqlQueries.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution/DatabaseConnectionRunnerTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution/CsvsqlDatabase.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0300-snip-csv-reports-a-file-name-net-refuses-as-python-does-and-never-runs-a-query-files-name-as-sql.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-509 — Report an unopenable file as Python's OSError in csvgrep -f and csvpy

## Goal

`snip csv csvgrep -f` and `snip csv csvpy`, given a file name the system cannot open, report it as Python does instead of ending `snip` with an unhandled .NET exception.

## Context

BL-478 fixed this for the input file every tool reads, in `PythonOpenError.From` (`Snip.Csvkit.Arguments`, `Input/`, ADR-0184). `MatchFile.ReadBytes` (csvgrep) and `CsvpyFileOpening.Open` (csvpy) hold their own older copy, which translates only a missing file, a denied one and a directory: on Windows `csvgrep -c 1 -f q*.txt data.csv` with no match throws an unhandled `IOException`. Replace both copies with `PythonOpenError.From`; `MatchFile` puts its message inside `FileType`'s `can't open` text. `CsvsqlQueries.TextOf` (`csvsql --query`) has a third copy: it does not crash, but runs the name of a query file another process holds locked as SQL, where `open(query)` raises `PermissionError`.

## Acceptance criteria

- [x] Unit tests over a fake `OpenFile` pin the standard error and exit code of `csvgrep -f` and of `csvpy` for an `IOException` with HResult 0x8007007B (an invalid name).
- [x] A unit test pins `PermissionError` for a `csvsql --query` file whose opening throws HResult 0x80070020 (a sharing violation), while text that is no path still runs as SQL.
- [x] None of the three files words an `[Errno` message itself.
- [x] Snip.Csvkit.Csvgrep.UnitLibrary, Snip.Csvkit.Csvpy.UnitLibrary and Snip.Csvkit.Csvsql.UnitLibrary meet the coverage and complexity gates.

## Notes

- `PythonOpenError.From` gives a directory on Windows `PermissionError`, or `FileNotFoundError` after a last backslash (BL-508, ADR-0304). The tests here that pin `IsADirectoryError` need an answer for each platform.
- `touches` widened: `CsvsqlDatabase.cs` lets a test choose how a query file fails to open, on a file that really exists (its fake `locked.sql` did not, and is gone); csvpy's `CLAUDE.md` described the old directory answer; ADR-0300 records the decisions. No other task in Doing names them.
- `--query` asks `Path.Exists`, as csvsql.py line 248 asks `os.path.exists`: a file that exists but cannot be opened is an error, never SQL.
- A NUL or blank name threw `ArgumentException` here too, and is fixed here. The same crash in the input file every tool reads is BL-749.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5f006c30 b5eb1d03 9ccae7db 8bc3fef6.
- 2026-12-23: Doing -> Done. csvgrep -f, csvpy and csvsql --query report every file the system cannot open as Python's error, and a query file that exists is never run as SQL

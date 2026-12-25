---
id: BL-752
title: Read a csvkit input path holding .. as the system does off Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-510]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/SheetFilePath.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/SheetFilePathTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvTool.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/Execution/CsvsqlQueries.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution/DatabaseConnectionRunnerTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing/DiskSqliteFileStore.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing/DiskSqliteFileStoreTests.cs, Documentation/Planning/Decisions/ADR-0305-in2csv-creates-a-sheets-file-where-open-does-also-for-a-name-that-leaves-the-folder.md, Documentation/Planning/Decisions/ADR-0308-csvkit-tools-open-an-input-file-with-the-sharing-cpython-s-open-has.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-752 — Read a csvkit input path holding .. as the system does off Windows

## Goal

Off Windows, a csvkit tool given `missing/../data.csv` reports `FileNotFoundError` as upstream does, and follows a link in front of `..`.

## Context

.NET takes `x/..` out of a path's text before the system sees it. Measured on Linux: `in2csv nodir/../plain.xls` exits 1 with `FileNotFoundError: [Errno 2] No such file or directory: 'nodir/../plain.xls'`, and snip converts the file. BL-510 solved this for the files `--write-sheets` creates, in `SheetFilePath` (ADR-0305), which could move to `Snip.Csvkit.Arguments` for both. On Windows `open` reads `..` as .NET does.

## Acceptance criteria

- [x] A unit test pins that a missing directory in front of `..` is `FileNotFoundError` off Windows, and that Windows opens the file.
- [x] The changed libraries meet the coverage and complexity gates.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: off Windows `link/../data.csv` can read another file than csvkit does, without a message (from the code and how .NET shortens a path; not run).
- 2026-12-24: Run on Linux beside csvkit 2.2.0. `link/../data.csv` and `missing/../data.csv` were already right for the input files (BL-511). Still
  wrong, and fixed here: a file, a link to itself or a directory that may not be searched in front of `..` read `data.csv` without a message
  in every tool; a `--db` link holding `..` behind a link to a directory opened another database.
- `touches` widened: `SheetFilePath` moved to `Snip.Csvkit.Arguments` as `SystemPathFollowing`, which the database store now uses; `csvsql --query`
  asked .NET whether the path exists; ADR-0305 and ADR-0308 amended. No other task in Doing names these files.
- 2026-12-24: The final code run on Linux as an ordinary user: all 20 csvkit unit test projects pass, and 116 command lines over every csvkit tool that
  opens a file by name give the output, exit code and files of csvkit 2.2.0, compressed inputs and `--db` paths included. macOS is left to CI.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: de58d4bb f0ed7fc2.
- 2026-12-24: Doing -> Done. Off Windows every csvkit tool opens, or fails to open, a path holding .. as csvkit does.

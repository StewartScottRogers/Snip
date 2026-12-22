---
id: BL-478
title: Report an unopenable file name as Python's OSError in csvkit's input layer
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/PythonOpenError.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/PythonOpenErrorTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0184-csvkit-tools-name-a-file-that-cannot-be-opened-as-cpythons-open-does.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-478 — Report an unopenable file name as Python's OSError in csvkit's input layer

## Goal

A csvkit tool given a file name the system cannot open for a reason other than missing or forbidden reports it as Python does and exits 1, instead of ending `snip` with an unhandled .NET exception.

## Context

Found by BL-224, and not caused by it: on Windows `snip csv csvcut q*.csv` with no match passes `q*.csv` on, and `File.OpenRead` throws a plain `IOException` ("The filename, directory name, or volume label syntax is incorrect") that `CsvkitInputFile.ReadAllBytes` does not translate, so `snip` crashes with a stack trace. CPython's `open` raises `OSError: [Errno 22] Invalid argument: 'q*.csv'` there (confirm the errno for ERROR_INVALID_NAME, 123, in CPython 3.14.11's `PC/errmap.h`). Other `IOException`s to consider: a file locked by another process (`PermissionError`, errno 13) and a path that is too long.

## Acceptance criteria

- [x] Unit tests over a fake `openFile` pin the `PythonException` for an invalid name and for a sharing violation.
- [x] On Windows `snip csv csvcut q*.csv`, where nothing matches, writes one `OSError: ...` line to standard error and exits 1.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- `touches` widened to a new file `PythonOpenError.cs`, so csvgrep, csvpy and in2csv can share the mapping (BL-491, BL-492), with its tests, the licence record in CLAUDE.md and ADR-0184. No task in Doing holds them.
- Measured with `_wopen` in `ucrtbase.dll`, which CPython calls: 123 gives errno 22, 32 gives 13. .NET's exceptions were measured on Windows and on Linux (WSL).
- csvstack, csvjoin, csvsql and in2csv's text formats all open their inputs through `CsvkitInputFile`, so they are fixed here.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 166b314e 2f18ac72 a7d6ebd3.
- 2026-12-22: Doing -> Done. csvkit tools report an invalid, locked or too long file name as Python's OSError and exit 1

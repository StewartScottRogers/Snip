---
id: BL-478
title: Report an unopenable file name as Python's OSError in csvkit's input layer
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs]
requirement: none
created: 2026-12-21
completed:
---
# BL-478 — Report an unopenable file name as Python's OSError in csvkit's input layer

## Goal

A csvkit tool given a file name the system cannot open for a reason other than missing or forbidden reports it as Python does and exits 1, instead of ending `snip` with an unhandled .NET exception.

## Context

Found by BL-224, and not caused by it: on Windows `snip csv csvcut q*.csv` with no match passes `q*.csv` on, and `File.OpenRead` throws a plain `IOException` ("The filename, directory name, or volume label syntax is incorrect") that `CsvkitInputFile.ReadAllBytes` does not translate, so `snip` crashes with a stack trace. CPython's `open` raises `OSError: [Errno 22] Invalid argument: 'q*.csv'` there (confirm the errno for ERROR_INVALID_NAME, 123, in CPython 3.14.11's `PC/errmap.h`). Other `IOException`s to consider: a file locked by another process (`PermissionError`, errno 13) and a path that is too long.

## Acceptance criteria

- [ ] Unit tests over a fake `openFile` pin the `PythonException` for an invalid name and for a sharing violation.
- [ ] On Windows `snip csv csvcut q*.csv`, where nothing matches, writes one `OSError: ...` line to standard error and exits 1.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 166b314e 2f18ac72 a7d6ebd3.

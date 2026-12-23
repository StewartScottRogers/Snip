---
id: BL-508
title: Report a directory given to a csvkit tool on Windows as Python's PermissionError
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-478]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/PythonOpenError.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input]
requirement: none
created: 2026-12-22
completed:
---
# BL-508 — Report a directory given to a csvkit tool on Windows as Python's PermissionError

## Goal

On Windows a directory given where a csvkit tool expects a file is reported as `PermissionError: [Errno 13] Permission denied`, as CPython does there; Linux and macOS keep `IsADirectoryError: [Errno 21]`.

## Context

ADR-0091 chose the POSIX answer on every platform. Since ADR-0175 expands wildcards on Windows as csvkit does, `*` there often matches a directory, so the difference now shows. Measured by BL-478: `_wopen`, which CPython's `Modules/_io/fileio.c` line 413 calls, gives errno 13 for a directory, with or without a trailing slash. .NET reports the trailing-slash form as `DirectoryNotFoundException`, which `PythonOpenError.From` turns into `FileNotFoundError`. ADR-0184 describes the rest of the mapping; record this decision in an ADR.

## Acceptance criteria

- [ ] Unit tests pin `PermissionError` for a directory, with and without a trailing slash, when the platform is Windows, and `IsADirectoryError` when it is not, with the platform given as a parameter.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 2bdf8dcd a7d6ebd3.

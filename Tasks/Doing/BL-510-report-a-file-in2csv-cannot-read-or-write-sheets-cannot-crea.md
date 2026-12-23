---
id: BL-510
title: Report a file in2csv cannot read or --write-sheets cannot create as Python's OSError
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-478]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvFiles.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvBinaryConversion.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-510 — Report a file in2csv cannot read or --write-sheets cannot create as Python's OSError

## Goal

`snip csv in2csv` reports an Excel, DBF or other binary input it cannot open, and a `--write-sheets` file it cannot create, as Python does, instead of ending `snip` with an unhandled .NET exception.

## Context

BL-478 fixed this for text input, in `PythonOpenError.From` (`Snip.Csvkit.Arguments`, `Input/`, ADR-0184). `In2csvFiles.ReadAllBytes` holds an older copy that translates only a missing file, a denied one and a directory, so on Windows `in2csv q*.xlsx` with no match throws an unhandled `IOException`. `In2csvBinaryConversion.WriteFile` calls `CreateFile` with no translation at all, so a read-only or locked sheet file crashes on every platform. Upstream opens it with `open(filename, 'w')`, whose errors have the same form.

## Acceptance criteria

- [ ] Unit tests over fake `OpenFile` and `CreateFile` functions pin the standard error and exit code for an `IOException` with HResult 0x8007007B (an invalid name) from each, and for an `UnauthorizedAccessException` from `CreateFile`.
- [ ] `In2csvFiles.cs` words no `[Errno` message itself.
- [ ] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

- `PythonOpenError.From` gives a directory on Windows `PermissionError`, or `FileNotFoundError` after a last backslash (BL-508, ADR-0304). The tests here that pin `IsADirectoryError` need an answer for each platform.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e5e5c256 58160459 5e23bed6.

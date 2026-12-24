---
id: BL-751
title: Report a --write-sheets file in2csv cannot finish writing as Python's OSError
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-510]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvFiles.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvBinaryConversion.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvSheetFileTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-751 — Report a --write-sheets file in2csv cannot finish writing as Python's OSError

## Goal

`in2csv --write-sheets` reports a sheet file whose writing fails, for example on a full disk, as Python does, instead of ending `snip` with an unhandled .NET exception.

## Context

BL-510 covered creating the file (`In2csvFiles.CreateSheetFile`). The bytes are written, and flushed when the stream is disposed, in `In2csvBinaryConversion.WriteFile`, outside that. Measured on Linux with the second sheet's file a link to `/dev/full`: in2csv exits 1 with `OSError: [Errno 28] No space left on device`, with no path; snip exits 134 with a stack trace. `PythonOpenError` always adds the path, so it needs a form without one, or in2csv its own.

## Acceptance criteria

- [ ] A unit test over a fake `CreateFile` whose stream throws an `IOException` with HResult 28 when written, and one when disposed, pins `OSError: [Errno 28] ...` without a path and exit code 1.
- [ ] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: db261b6c 5e23bed6.

---
id: BL-751
title: Report a --write-sheets file in2csv cannot finish writing as Python's OSError
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-510]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvFiles.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvBinaryConversion.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvSheetFileTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/PythonWriteError.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/PythonWriteErrorTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-751 — Report a --write-sheets file in2csv cannot finish writing as Python's OSError

## Goal

`in2csv --write-sheets` reports a sheet file whose writing fails, for example on a full disk, as Python does, instead of ending `snip` with an unhandled .NET exception.

## Context

BL-510 covered creating the file (`In2csvFiles.CreateSheetFile`). The bytes are written, and flushed when the stream is disposed, in `In2csvBinaryConversion.WriteFile`, outside that. Measured on Linux with the second sheet's file a link to `/dev/full`: in2csv exits 1 with `OSError: [Errno 28] No space left on device`, with no path; snip exits 134 with a stack trace. `PythonOpenError` always adds the path, so it needs a form without one, or in2csv its own.

## Acceptance criteria

- [x] A unit test over a fake `CreateFile` whose stream throws an `IOException` with HResult 28 when written, and one when disposed, pins `OSError: [Errno 28] ...` without a path and exit code 1.
- [x] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

- `In2csvFiles.WriteSheetFile` creates the file (still outside the write's catch, so `SideEffectGate` is asked first and its refusal
  passes through), writes it and closes it, and reports the first failure. `PythonWriteError`, new and in in2csv's own library because
  BL-749 holds `Snip.Csvkit.Arguments`, words it without a path. `touches` widened to it, its tests and the project's `CLAUDE.md`.
- Reproduced before the change in a Linux container: exit 134 both when a small sheet failed at the flush on dispose and when a large
  one failed at the write. A file past the size limit (`EFBIG`) crashed too, as .NET throws `ArgumentOutOfRangeException` for it; fixed here.
- Measured from csvkit: only `ENOSPC`'s text and exit code on Linux (Context). The other numbers (`EFBIG`, and Windows' disk full, lock
  violation and denied write) follow the C library and Windows' C runtime, not a run of csvkit.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: db261b6c 5e23bed6.
- 2026-12-24: Doing -> Done. in2csv --write-sheets reports a failed write or close as Python's OSError without a path, exit code 1.

---
id: BL-259
title: Name agate's FieldSizeLimitError in csvkit's exception handler
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/CsvkitExceptionHandler.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Common/CsvkitExceptionHandlerTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-259 — Name agate's FieldSizeLimitError in csvkit's exception handler

## Goal

A csvkit tool whose input has a field over `-z`/`--maxfieldsize` writes `FieldSizeLimitError: CSV contains a field longer than ...` to standard error (exit 1), as csvkit 2.2.0 does, not `AgateFieldSizeLimitException: ...`.

## Context

Found by BL-145 (csvcut). `CsvkitExceptionHandler.QualifiedTypeName` falls back to `error.GetType().Name` for `AgateFieldSizeLimitException`, which is not a `PythonException`. csvkit's handler (`csvkit/cli.py` lines 332-350) prints `type.__name__`, which is agate's `FieldSizeLimitError` (`agate/exceptions.py`, agate 1.14.2); with `-v` the traceback's last line names `agate.exceptions.FieldSizeLimitError`. Every csvkit tool (csvclean, csvcut, ...) reaches it through the handler.

## Acceptance criteria

- [x] `CsvkitExceptionHandler.FormatReport` names an `AgateFieldSizeLimitException` `FieldSizeLimitError`, and `agate.exceptions.FieldSizeLimitError` with `-v`, pinned by unit tests in `CsvkitExceptionHandlerTests.cs`.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- The name is one more arm in `QualifiedTypeName`. csvpy, csvsort and csvstat already renamed the exception themselves; BL-565 removes that.
- Verify: the solution's fast tests passed except the timed fzf test `Reset_HundredThousandItemsAndAChangedQuery_FinishesWithinFiveSeconds` (7.2 s on the loaded PC); alone it passed in 1 s.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 886970aa a7d6ebd3.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 886970aa a7d6ebd3.
- 2026-12-22: Doing -> Done. Every csvkit tool now names a field over -z as FieldSizeLimitError, agate.exceptions.FieldSizeLimitError with -v.

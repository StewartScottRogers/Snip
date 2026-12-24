---
id: BL-752
title: Read a csvkit input path holding .. as the system does off Windows
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-510]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/SheetFilePath.cs]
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

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a path through a directory that does not exist shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins that a missing directory in front of `..` is `FileNotFoundError` off Windows, and that Windows opens the file.
- The changed libraries meet the coverage and complexity gates.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a path through a directory that does not exist shows it.

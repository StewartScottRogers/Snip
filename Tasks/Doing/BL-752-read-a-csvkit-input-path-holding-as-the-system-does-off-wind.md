---
id: BL-752
title: Read a csvkit input path holding .. as the system does off Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-510]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/SheetFilePath.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-752 — Read a csvkit input path holding .. as the system does off Windows

## Goal

Off Windows, a csvkit tool given `missing/../data.csv` reports `FileNotFoundError` as upstream does, and follows a link in front of `..`.

## Context

.NET takes `x/..` out of a path's text before the system sees it. Measured on Linux: `in2csv nodir/../plain.xls` exits 1 with `FileNotFoundError: [Errno 2] No such file or directory: 'nodir/../plain.xls'`, and snip converts the file. BL-510 solved this for the files `--write-sheets` creates, in `SheetFilePath` (ADR-0305), which could move to `Snip.Csvkit.Arguments` for both. On Windows `open` reads `..` as .NET does.

## Acceptance criteria

- [ ] A unit test pins that a missing directory in front of `..` is `FileNotFoundError` off Windows, and that Windows opens the file.
- [ ] The changed libraries meet the coverage and complexity gates.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: off Windows `link/../data.csv` can read another file than csvkit does, without a message (from the code and how .NET shortens a path; not run).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: de58d4bb f0ed7fc2.

---
id: BL-577
title: snip data treats an empty comment prefix as mlr 6.24.0 does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-420]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-577 — snip data treats an empty comment prefix as mlr 6.24.0 does

## Goal

`--pass-comments-with ''` and `--skip-comments-with ''` give mlr 6.24.0's output for CSV, TSV and CSV-lite.

## Context

Measured in BL-420 on `//hello`, `a,b`, `1,2` (tabs for TSV). With an empty prefix mlr --icsv exits 1 with `mlr: for CSV, the comment prefix must be a single character`; TSV and CSV-lite treat every line as a comment, so pass writes the file as it is and skip writes nothing, both with exit 0. snip data reads the lines as data with either flag and fails with a header/data length mismatch.

The cause is `MillerFormatSettings.ReaderOptions`, which turns an empty `CommentString` into `#`. That is right only when no comment flag was given; `CsvRecordReader` already refuses an empty prefix.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: nobody gives an empty comment prefix in ordinary use. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test in Snip.Miller.UnitTests pins mlr 6.24.0's measured output, error text and exit code for both flags with an empty prefix, for CSV, TSV and CSV-lite.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.UnitLibrary.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): nobody gives an empty comment prefix in ordinary use.

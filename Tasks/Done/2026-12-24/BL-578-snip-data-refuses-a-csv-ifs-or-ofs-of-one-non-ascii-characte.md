---
id: BL-578
title: snip data refuses a CSV IFS or OFS of one non-ASCII character as mlr 6.24.0 does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv, Original/Miller/Snip.Miller.Formats.UnitTests/Csv]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-578 — snip data refuses a CSV IFS or OFS of one non-ASCII character as mlr 6.24.0 does

## Goal

`snip data --icsv --ifs é` and `--ocsv --ofs é` fail with mlr 6.24.0's message.

## Context

Measured in BL-420: mlr counts bytes, so `mlr --icsv --ojson --ifs é cat u.csv` exits 1 with `mlr: for CSV, IFS can only be a single character`, and `mlr --csv --ofs é cat u.csv` with `mlr: for CSV, OFS can only be a single character`. snip data accepts both. `CsvRecordReader.FieldSeparatorOf` and the `CsvRecordWriter` constructor check `Length != 1`, which counts UTF-16 units; `CsvRecordReader.CheckCommentPrefix` shows the byte count.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: snip does what was asked, where mlr refuses it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests in Snip.Miller.Formats.UnitTests pin mlr 6.24.0's message for a one-character, two-byte IFS and OFS in CSV.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.Formats.UnitLibrary.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): snip does what was asked, where mlr refuses it.

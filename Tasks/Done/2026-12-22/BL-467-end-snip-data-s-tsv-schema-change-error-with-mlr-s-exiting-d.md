---
id: BL-467
title: End snip data's TSV schema change error with mlr's exiting due to data error line
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Tsv/TsvRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Tsv, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/TsvSchemaChangeDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-467 — End snip data's TSV schema change error with mlr's exiting due to data error line

## Goal

A TSV schema change error in snip data ends with the `mlr: exiting due to data error` line, as mlr 6.24.0's does.

## Context

Found in BL-177. Measured: `mlr --ijsonl --otsv cat` on `{"a":1,"n":null}` then `{"b":2}` writes `mlr: TSV schema change: first keys "a<TAB>n"; current keys "b"` and then `mlr: exiting due to data error` on stderr, and exits 1. snip data writes only the first line. `TsvRecordWriter` makes the message; `CsvRecordWriter` already adds the second line.

## Acceptance criteria

- [x] A unit test in Snip.Miller.Formats.UnitTests pins both lines for the measured input.
- [x] `Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/TsvSchemaChangeDifferentialTests.cs` compares the command lines above with the pinned mlr 6.24.0 and passes, and the BL-467 line is gone from KnownDifferences.txt.
- [x] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2d56eeef 06962f56 afa6a2f6.
- 2026-12-22: Doing -> Done. a TSV schema change error in snip data ends with mlr: exiting due to data error, as mlr 6.24.0's does

---
id: BL-781
title: Go on with the next batch after a CSV, TSV or PPRINT row of the wrong length, as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-517]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRowLengthErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-781 — Go on with the next batch after a CSV, TSV or PPRINT row of the wrong length, as mlr does

## Goal

When a CSV, CSV-lite, TSV or PPRINT row has the wrong length, `snip data` drops the rest of that batch of lines and reads on, as mlr 6.24.0 does, and reports the last such error at the end.

## Context

Found in BL-517, measured with mlr 6.24.0 on 5,000 rows of which row 1,200 has three fields for a header of two, `--ojsonl cat`:

- `--icsv`, `--icsvlite`, `--itsv`: mlr prints 4,700 records with the default batch and 4,999 with `--records-per-batch 1`; snip prints 1,199 with both. Message and exit code 1 are the same when one row is wrong.
- PPRINT input with `--records-per-batch 1`: each wrong row is an error of its own and the last is reported.
- Comments after the wrong row in its batch are dropped as well (`--pass-comments`).

The cause: `MillerRecordStream.TryRead` ends the input at the first `MillerFormatException`. In mlr the reader sends the error, gives up the rest of the batch and takes the next batch. A batch counts lines (rows for CSV), the header and comments included, not records. JSON and YAML readers end their input instead (BL-770 is about JSON).

Not measured: `join`'s left file with several wrong rows, and `NR` and `FNR` after the error.

## Acceptance criteria

- [ ] `MillerRowLengthErrorDifferentialTests` compares a wrong row in the first, a middle and the last batch, for the four formats, with the default batch size and with 1, with mlr byte for byte.
- [ ] Unit tests pin the records kept and the error reported, and the line of `KnownDifferences.txt` that names BL-781 is gone.
- [ ] dotnet build is clean, the fast tests are green and `Measure-CodeQuality.ps1 -Library` passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.

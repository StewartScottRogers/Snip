---
id: BL-857
title: Drop a byte order mark and start a new header at an empty line in snip data's TSV reader as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Tsv, Original/Miller/Snip.Miller.Formats.UnitTests/Tsv, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTrivialInputLinesDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-857 — Drop a byte order mark and start a new header at an empty line in snip data's TSV reader as mlr does

## Goal

`snip data --itsv` reads a file that starts with a byte order mark, and an empty line under `--implicit-csv-header`, as mlr 6.24.0 does.

## Context

Found by BL-661 while it compared TSV input with the pinned mlr. Both faults are in `TsvRecordReader` and older than that task.

- **Byte order mark.** Over a file of the mark, `a<TAB>b`, `1<TAB>2`, `mlr --itsv --ojsonl cat` gives `{"a": 1, "b": 2}`; snip keeps the mark in the first field's name, so `$a` is absent. `CsvFormat.WithoutByteOrderMark` is what the CSV and CSV-lite readers use on line 1.
- **Empty line under an implicit header.** `getRecordBatchImplicitTSVHeader` in `pkg/input/record_reader_tsv.go` forgets the header at an empty line. Over `a<TAB>b`, an empty line, `x<TAB>y<TAB>z`, `mlr --itsv --implicit-csv-header --ojsonl cat` gives `{"1": "a", "2": "b"}` and `{"1": "x", "2": "y", "3": "z"}`, exit 0; snip stops with `mlr: TSV header/data length mismatch 2 != 3 at filename sch.tsv line 3`, exit 1.

## Acceptance criteria

- [x] Differential cases of TSV input with a byte order mark, with and without an implicit header, match mlr 6.24.0.
- [x] Differential cases of `--itsv --implicit-csv-header` with an empty line between lines of different lengths match mlr 6.24.0.
- [x] Each fix has a unit test in `Snip.Miller.Formats.UnitTests`; dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-25: The mark was measured in every reader: from a file, a second file, standard input, a prepipe, gzip and join's left file. Only TSV was wrong with one mark before data; two rarer differences are in `KnownDifferences.txt`, for which `touches` was widened.

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: be15e085 421df1ac d4d7930b.
- 2026-12-25: Doing -> Done. TSV input drops a byte order mark and starts a new implicit header at an empty line, as mlr 6.24.0 does

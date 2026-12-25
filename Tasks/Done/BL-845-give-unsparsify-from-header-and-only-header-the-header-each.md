---
id: BL-845
title: Give unsparsify --from-header and --only-header the header each record was read under
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary, Original/Miller/Snip.Miller.Formats.UnitTests, Original/Miller/Snip.Miller.Verbs.Join.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Join.UnitTests, Original/Miller/Snip.Miller.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecordContextDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0126-miller-reshape-verbs-contract-and-known-differences.md]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-845 — Give unsparsify --from-header and --only-header the header each record was read under

## Goal

`unsparsify --from-header` and `--only-header` work on every record that has a header line, as in mlr 6.24.0.

## Context

Found by BL-655. `UnsparsifyStreamingTransformer` reads `RecordContext.HeaderFieldNames`, but nothing sets it: `MillerRecordStream.Send` leaves it null, so both flags do nothing in snip.

Measured with mlr 6.24.0 on `a,b` with the row `1,2`: `cut -f a then unsparsify --from-header` gives `a=1,b=` for CSV, CSV-lite, TSV, PPRINT and `--implicit-csv-header` (names `1` and `2`), and snip gives `a=1`. Each record keeps its own file's header through `tac` and `sort`; those verbs already hand the context on (BL-655). An unpaired left record of `join` has the header of the left file (CSV-lite: that of its own block), and none when the left file is DKVP, whatever the main input is; `LeftRecord.ContextIn` makes that context. One header list can be shared by all records read under it.

## Acceptance criteria

- [x] Differential tests compare both flags with mlr for each format with a header, for `--implicit-csv-header`, `--ragged` and two files with different headers, and after `tac`, `sort` and `join --np --ul` (with and without `-s`).
- [x] Each library changed has unit tests of the header its records carry.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-24: `touches` widened for one line in `KnownDifferences.txt` that BL-720 left out, and for ADR-0126, which said the header was still to be wired.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 0896a527 fec06af4 45a3a303.
- 2026-12-25: Doing -> Done. Both flags match mlr 6.24.0 for every format with a header, after verbs that hold or make records, and for join's unpaired left records

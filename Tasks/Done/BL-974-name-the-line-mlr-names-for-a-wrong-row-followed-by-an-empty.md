---
id: BL-974
title: Name the line mlr names for a wrong row followed by an empty line in snip data on Linux
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRowLengthErrorDifferentialTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv, Original/Miller/Snip.Miller.Formats.UnitTests/Csv]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-974 — Name the line mlr names for a wrong row followed by an empty line in snip data on Linux

## Goal

On Linux `snip data` names the same line as mlr 6.24.0 in `CSV header/data length mismatch`, when the wrong row is followed by an empty line.

## Context

Integration tests run 52030907530 (commit 7a69c265) failed on ubuntu-latest, while the workflow stayed green:
`Data_EmptyLineAfterTheWrongRow_MatchesMlr ("4")` in `MillerRowLengthErrorDifferentialTests`, added by BL-783 (ADR-0455).
`mlr --icsvlite --ojsonl --records-per-batch 4 cat blocks.csv` says `... at filename blocks.csv line 2`; snip says `line 3`.
The Windows job passed. The cause is not known: whether mlr's number is the same on every run is to be measured first.
It blocks the merge of `work/dark-factory` into `master`.

## Acceptance criteria

- [x] The cause is written under Notes, with runs of mlr on Linux that show it.
- [x] `MillerRowLengthErrorDifferentialTests` passes 20 times of 20 on Linux and once on Windows, and still fails when snip names a line mlr does not.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

Cause: mlr 6.24.0 itself differs from run to run. It may end before it has taken the last error, and then names an earlier one.
The task's test had wrong rows in its last batches. mlr Linux x64, `--icsvlite --ojsonl cat blocks.csv`, 500 runs each in a container with 4 processors:

| batch | usual line | other line |
|---|---|---|
| 2 | 7 (495 runs) | 6 (5 runs) |
| 3 | 3 (496 runs) | 2 (4 runs) |
| 4 | 3 (395 runs) | 2 (105 runs) |

snip always names the usual line, so snip is not changed. The test now reads a file of 2500 good rows after `blocks.csv`; with it mlr gave
the usual line in 1000 runs of 1000 for each batch size, on 1 processor. Empty lines after the wrong rows were not enough (2000 still
gave the other line in 2 runs of 300). The comparison stays byte for byte. One line in `KnownDifferences.txt` notes the difference.
Linux: 22 of 22 passed in each of 20 runs; Windows: 22 of 22, once. With snip made to name one line too many, 5 of the 22 failed on Linux.
No unit library changed, so there is no coverage to measure.
The macOS failure of the same run (`Import_CraftedExport_MatchesGdu`) is BL-906.
## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 2bf44932 9d52a241 45a3a303.
- 2026-12-26: Doing -> Done. mlr itself sometimes names an earlier line; the test now reads good rows after the wrong ones and passes 20 of 20 on Linux

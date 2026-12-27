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
completed:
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

- [ ] The cause is written under Notes, with runs of mlr on Linux that show it.
- [ ] `MillerRowLengthErrorDifferentialTests` passes 20 times of 20 on Linux and once on Windows, and still fails when snip names a line mlr does not.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 2bf44932 9d52a241 45a3a303.

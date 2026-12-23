---
id: BL-645
title: Read no left file when join's left format is gen
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-620, BL-629]
touches: [Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftRecordsTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerGenDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-645 — Read no left file when join's left format is gen

## Goal

`snip data join` with a generated left side (`--igen`, or `join -i gen`) opens no left file, as mlr 6.24.0.

## Context

Found in BL-620. Measured: `mlr --gen-stop 2 --ojson join -j i -f nosuch.csv` writes the two paired records, exit 0. `snip data` answers `mlr: open nosuch.csv: ...`, exit 1, because `MillerJoinLeftRecords.Read` opens the file before it reads. `MillerRecordStream.SendInputs` shows how the main input avoids it: `GenRecordReader.FormatName` and `TextReader.Null`.

## Acceptance criteria

- [ ] `--gen-stop 2 --ojson join -j i -f nosuch.csv` and `--icsv --ojson join -i gen --gen-stop 3 --gen-field-name a -j a -f nosuch.csv in.csv` match mlr 6.24.0 in `MillerGenDifferentialTests`.
- [ ] A unit test pins that a left file of format `gen` is not opened.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.

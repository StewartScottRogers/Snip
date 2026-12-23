---
id: BL-532
title: "Write the output of a command print pipes to after the records, as mlr 6.24.0 does"
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-532 — "Write the output of a command print pipes to after the records, as mlr 6.24.0 does"

## Goal

The output of a command that `print | "cmd"` starts stands where mlr 6.24.0 puts it against the records.

## Context

Found in BL-519. For `--icsv --ojson put -q 'print | "cat", "hi"; emit > stdout, $*' in.csv`, mlr writes the records and then `hi` lines, in two runs out of two; `snip data` writes the `hi` lines first, on Windows. mlr waits for its commands at the end of the stream; measure whether its order holds for larger input before pinning it, as the two processes share standard output.

## Acceptance criteria

- [ ] The command line above gives the same standard output from snip and mlr 6.24.0, or the Notes show by measurement that mlr's own order varies.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.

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
completed: 2026-12-24
---
# BL-532 — "Write the output of a command print pipes to after the records, as mlr 6.24.0 does"

## Goal

The output of a command that `print | "cmd"` starts stands where mlr 6.24.0 puts it against the records.

## Context

Found in BL-519. For `--icsv --ojson put -q 'print | "cat", "hi"; emit > stdout, $*' in.csv`, mlr writes the records and then `hi` lines, in two runs out of two; `snip data` writes the `hi` lines first, on Windows. mlr waits for its commands at the end of the stream; measure whether its order holds for larger input before pinning it, as the two processes share standard output.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: two processes share the output, and mlr's own order was seen only for tiny input. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The command line above gives the same standard output from snip and mlr 6.24.0, or the Notes show by measurement that mlr's own order varies.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.UnitLibrary.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): two processes share the output, and mlr's own order was seen only for tiny input.

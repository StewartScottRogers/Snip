---
id: BL-579
title: snip data reports a DSL parse error before a CSV reader's refusal of its options as mlr 6.24.0 does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-531]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-579 — snip data reports a DSL parse error before a CSV reader's refusal of its options as mlr 6.24.0 does

## Goal

A bad DSL expression is reported before a CSV reader's refusal of its separators or comment prefix, as mlr 6.24.0 does.

## Context

Measured in BL-420: `mlr --icsv --ojson --ifs ';;' put '$x=' sl.csv` and `mlr --icsv --ojson --pass-comments-with // put '$x=' sl.csv` exit 1 with `mlr: cannot parse DSL expression.` and `mlr: parse error: unexpected EOF ("")`. snip data exits 1 with the CSV reader's message, because `MillerRun` makes the reader before it builds the verbs. An unknown verb is already reported first by both. BL-531 moves the same check for `--fw` with barred input; a bad `--ifs-regex` stays before the DSL error.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only which error is named first differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test in Snip.Miller.UnitTests pins mlr 6.24.0's measured error text and exit code for both command lines.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.UnitLibrary.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only which error is named first differs.

---
id: BL-750
title: Stop snip data as mlr does when invqnorm is given NaN
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-516]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/NormalDistribution.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/LibraryMathFunctionsTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-750 — Stop snip data as mlr does when invqnorm is given NaN

## Goal

`snip data` stops as mlr 6.24.0 does when the DSL function `invqnorm` is given NaN.

## Context

Found in BL-516 (ADR-0306). `mlr -n put 'end{print invqnorm(sqrt(-1))}'` writes
`mlr: internal coding error: max iterations 30 exceeded in invqnorm.` on standard error and exits 1; snip data prints NaN and
exits 0. ADR-0106 decided that snip stops at 30 steps with its estimate because no double in (0, 1) was found to need more; it
does not mention NaN, which reaches mlr's limit every time. The code is `NormalDistribution.Invqnorm`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: NaN has no quantile, and snip says NaN. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins that invqnorm of NaN stops the run with mlr's measured message and exit code 1.
- `snip data -n put 'end{print invqnorm(sqrt(-1))}'` gives the pinned mlr's exit code, stdout and stderr, recorded under Notes.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): NaN has no quantile, and snip says NaN.

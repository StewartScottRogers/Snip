---
id: BL-528
title: Compute the Miller DSL's skewness as mlr does, to the last digit
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-468]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MomentFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats/MomentFunctionsTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-528 — Compute the Miller DSL's skewness as mlr does, to the last digit

## Goal

The DSL function `skewness` prints the same digits as mlr 6.24.0.

## Context

Found in BL-468. Measured on Windows: `mlr -n put 'end{print skewness([97,111,1.7])}'` prints -0.36104697068313796, snip data -0.36104697068313807; of 6,000 random three-element arrays 3,108 printed differently.

`MomentFunctions.Skewness` calls `Math.Pow(x, 1.5)`, the C runtime's pow; `ArithmeticFunctions.GoPower.Pow` is the port of Go's. That may not be the only cause: compare the order of operations of the numerator and denominator with mlr's own at v6.24.0 (BSD-2-Clause, ADR-0138), and check `kurtosis` and `var` on the same arrays.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the last digits differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- MomentFunctionsTests pins mlr's measured skewness of [97,111,1.7] and of at least four other arrays that differ today.
- skewness, kurtosis and var print the same as the pinned mlr on 1,000 or more random arrays, with the count recorded under Notes.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the last digits differ.

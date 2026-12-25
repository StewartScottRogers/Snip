---
id: BL-673
title: Order text by its UTF-8 bytes in Miller's sort function
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-634]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/HigherOrder, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MillerCollation.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSortTextOrderDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-673 — Order text by its UTF-8 bytes in Miller's sort function

## Goal

`sort` in the DSL, and `rank`, which sorts through it, order characters U+E000 to U+FFFF before characters past U+FFFF, as mlr 6.24.0 does.

## Context

Found by BL-634. `HigherOrder/MillerCollation.cs` and the lexical, case-folded and key orders in `HigherOrder/SortFunction.cs` use `string.CompareOrdinal`,
which compares UTF-16 units; Go compares UTF-8 bytes (ADR-0103 names the difference as a consequence). Measured: `mlr rank -f x` on U+1F600 and U+E000
gives ranks 2 and 1. From reading the code, snip gives 1 and 2; run it first. `Stats/MillerCollation.cs` in the same library already
compares as Go does, so the two classes can become one.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only characters past U+FFFF beside private ones show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `MillerSortTextOrderDifferentialTests` compares `sort` with no flags, `f`, `c` and `v`, and `rank`, on U+1F600 and U+E000, and matches mlr 6.24.0.
- `Snip.Miller.Dsl.Functions.UnitLibrary` holds one `MillerCollation`.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only characters past U+FFFF beside private ones show it.

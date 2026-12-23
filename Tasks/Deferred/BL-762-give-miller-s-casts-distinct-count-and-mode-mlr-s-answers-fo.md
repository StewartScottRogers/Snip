---
id: BL-762
title: Give Miller's casts, distinct_count and mode mlr's answers for an absent array element
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/TypeCastFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/BytesFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/SplitFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/CountingFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/AbsentElementTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-762 — Give Miller's casts, distinct_count and mode mlr's answers for an absent array element

## Goal

The Miller DSL functions that differ for a collection holding an absent element give mlr 6.24.0's answer.

## Context

Found by BL-521. With `$nosuch` a missing field, mlr stops with `mlr: internal coding error: absent-values should not have been assigned` and exit code 1 for `int([$nosuch])`, `float([$nosuch])`, `boolean({"a":[$nosuch]})`, `bytes([$nosuch])` and `splitnv([$nosuch],",")`; snip gives `(error)` and exit code 0. `distinct_count([$nosuch,""])` is 2 (snip: 1), `distinct_count([$nosuch,"(absent)"])` is 1 (snip: 2) and `mode(["(error)",$nosuch,""])` is `(error)` (snip: absent), so mlr groups an absent element under the text `(absent)`. The evaluator already raises the same error for output: `Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslValueText.cs`.

## Acceptance criteria

- [ ] Unit tests in Snip.Miller.Dsl.Functions.UnitTests pin mlr 6.24.0's measured answer or error for each call in Context.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.

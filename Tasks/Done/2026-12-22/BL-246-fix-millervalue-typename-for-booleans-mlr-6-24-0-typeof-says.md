---
id: BL-246
title: Fix MillerValue.TypeName for booleans: mlr 6.24.0 typeof says bool
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/MathCalls.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder/HigherOrderArguments.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder/SortFunction.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonRecordReader.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/BooleanTypeNameDifferentialTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-246 — Fix MillerValue.TypeName for booleans: mlr 6.24.0 typeof says bool

## Goal
MillerValue.TypeName gives "bool" for a boolean value, as mlr 6.24.0's typeof and asserting messages do.

## Context
Found in BL-195: `mlr -n put 'end{print typeof(true)}'` on the pinned mlr 6.24.0 prints `bool`, but `MillerValue.TypeNames` in Snip.Miller.Records has `boolean` (MillerValueTests pins that). BL-195's `MathCalls.Format` in Snip.Miller.Dsl.Functions.UnitTests/Math writes `bool` itself for boolean results as a stopgap; once TypeName is fixed, make Format use TypeName for every kind.

## Acceptance criteria

- [x] `MillerValue.True.TypeName` is `bool`, with the expected value measured on mlr 6.24.0 (`typeof(true)`).
- [x] Every other use of the boolean type name in Snip.Miller (grep `"boolean"` in Original/Miller) still matches mlr 6.24.0.
- [x] `MathCalls.Format` in Snip.Miller.Dsl.Functions.UnitTests/Math uses `TypeName` for every kind.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Commit 76cb2af7 had already made `TypeName` say `bool`, with `MillerValueTests` pinning it; measured again on mlr 6.24.0 (`typeof(true)` prints `bool`). What was left were three places that worked round the old name: `MathCalls.Format`, `HigherOrderArguments.TypeName` and `JsonRecordReader.JsonTypeName`. They now use `TypeName`, so `touches` gained the last two, `SortFunction` and a differential test.
- The `"boolean"` strings left in Original/Miller are the `boolean` function's name and the `is_boolean` predicate's, which mlr has under those names.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a1502b3c b448e0e2 4e60f07f afa6a2f6.
- 2026-12-22: Doing -> Done. typeof and every message say bool from MillerValue.TypeName, as mlr 6.24.0 does

---
id: BL-521
title: Give Miller's typing, cast, dot and counting functions mlr's answers for JSON null
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-238]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Typing/TypePredicates.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/TypeCastFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/BytesFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/SplitFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/DotFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/RegexMatchFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/CountingFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/ModularFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/LogisticFitFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/NullArgumentTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-521 — Give Miller's typing, cast, dot and counting functions mlr's answers for JSON null

## Goal

The Miller DSL functions that give a wrong answer for a JSON null give mlr 6.24.0's answer.

## Context

BL-238 made the JSON reader give `MillerValue.Null` and fixed the operator tables, comparisons and stats collation (NullOperandTests). These functions still differ, measured with `mlr --ijson --ojsonl put` on `{"g":null}`:

- `is_null($g)` is true and `is_not_null($g)` false (snip: false, true); `asserting_null($g)` passes and `asserting_not_null($g)` fails.
- `int($g)`, `float($g)`, `boolean($g)`, `bytes($g)`, `logifit($g,1,2)`, `madd($g,1,5)` and `msub($g,1,5)` give null (snip: `(error)`).
- `$g . 1` gives the string `1`, `1 . $g` the int 1, `$g . $g` null, and an absent beside null gives null (snip joins the text `null`).
- `$g =~ "n"` gives null (snip: true); `splitax($g,"l")` gives null (snip splits the text).
- `null_count` counts a null (`null_count([5,null,"b",true,"",[1],{"y":2},2.5,null])` is 3; snip: 1).

Printing a result after assigning it hides absent, because Miller skips an assignment of absent: print the expression itself.

## Acceptance criteria

- [ ] A unit test in Snip.Miller.Dsl.Functions.UnitTests pins mlr 6.24.0's measured type and text for a JSON null given to each function listed in Context, in each argument that takes a value.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 0717c9e0 73618814.

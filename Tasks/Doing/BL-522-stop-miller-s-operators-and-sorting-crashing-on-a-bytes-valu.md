---
id: BL-522
title: Stop Miller's operators and sorting crashing on a bytes value
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-238]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/ArithmeticDispositions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/BinaryDispositionTable.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/UnaryDispositionTable.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/MathDispositions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/ComparisonFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerCollectionEquality.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MillerCollation.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/BytesOperandTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-522 — Stop Miller's operators and sorting crashing on a bytes value

## Goal

Miller's operators, `min`, `max`, `<=>`, `==` and `sort_collection` give mlr 6.24.0's answers for a bytes value instead of ending in an unhandled exception.

## Context

Found in BL-238, which gave the same tables a place for null. `snip data -n put 'end{print bytes("a")+1}'` ends in an IndexOutOfRangeException, because the disposition tables, `ComparisonFunctions.CollatingRanks` and `MillerCollation.Ranks` have no bytes entry. Measured with mlr 6.24.0: `bytes("a")+1`, `-bytes("a")` and `min(bytes("a"),1)` give `(error)`, `bytes("a")<=>1` gives 1, `bytes("a")==bytes("a")` gives true, `sort_collection([bytes("a"),1])` gives `[1, "61"]`. BL-275 covers the word-named functions; this task covers the operators and the shared tables.

## Acceptance criteria

- [ ] A unit test pins mlr 6.24.0's measured type and text for a bytes operand on each side of every binary operator and of `min` and `max`, for each unary operator, and for `sort_collection`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 577972ba 73618814.

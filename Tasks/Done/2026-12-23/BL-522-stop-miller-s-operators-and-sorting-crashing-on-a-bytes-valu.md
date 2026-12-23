---
id: BL-522
title: Stop Miller's operators and sorting crashing on a bytes value
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-238]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/ArithmeticDispositions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/BinaryDispositionTable.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/UnaryDispositionTable.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/MathDispositions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/ComparisonFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerCollectionEquality.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MillerCollation.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/MinMaxFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String/DotFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/BytesBesideEveryOperandTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-522 — Stop Miller's operators and sorting crashing on a bytes value

## Goal

Miller's operators, `min`, `max`, `<=>`, `==` and `sort_collection` give mlr 6.24.0's answers for a bytes value instead of ending in an unhandled exception.

## Context

Found in BL-238, which gave the same tables a place for null. `snip data -n put 'end{print bytes("a")+1}'` ends in an IndexOutOfRangeException, because the disposition tables, `ComparisonFunctions.CollatingRanks` and `MillerCollation.Ranks` have no bytes entry. Measured with mlr 6.24.0: `bytes("a")+1`, `-bytes("a")` and `min(bytes("a"),1)` give `(error)`, `bytes("a")<=>1` gives 1, `bytes("a")==bytes("a")` gives true, `sort_collection([bytes("a"),1])` gives `[1, "61"]`. BL-275 covers the word-named functions; this task covers the operators and the shared tables.

## Acceptance criteria

- [x] A unit test pins mlr 6.24.0's measured type and text for a bytes operand on each side of every binary operator and of `min` and `max`, for each unary operator, and for `sort_collection`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

- The crashes this task describes were already fixed: BL-275 gave the disposition tables and `==` a bytes entry, and the later funct work the collations. What was left, found by measuring: `bytes . null` and `null . bytes` give the bytes (snip gave an error), and `max({"p":null,"q":bytes("a")})` gives an error (snip gave null), because mlr makes a bytes argument an error before it folds, but folds a map's values as they are.
- Widened `touches` with DotFunction.cs and MinMaxFunctions.cs, where those two fixes are; no task in Doing names them. The tests are in BytesBesideEveryOperandTests.cs, because Arithmetic/BytesOperandTests.cs already had the planned name. ArithmeticDispositions.cs, BinaryDispositionTable.cs, UnaryDispositionTable.cs, ComparisonFunctions.cs, MillerCollectionEquality.cs and Stats/MillerCollation.cs needed no change.
- mlr 6.24.0 stops with "Internal coding error" when an array element's `==` gives an error (`[bytes("a")] == [1+"abc"]`), and for `meaneb`, `variance`, `stddev`, `skewness` and `kurtosis` of some collections holding bytes. snip gives false (true for `!=`) and an error there.
- `null_count` of a collection still misses null, and `null . absent` still gives a string: both are BL-521's.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 577972ba 73618814.
- 2026-12-23: Doing -> Done. Bytes operands match mlr 6.24.0 in every operator, min, max and the collating sorts

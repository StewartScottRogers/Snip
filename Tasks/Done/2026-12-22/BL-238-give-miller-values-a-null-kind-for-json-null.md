---
id: BL-238
title: Give Miller values a null kind for JSON null
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-183]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValueKind.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonNull.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonValueWriter.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json/JsonRecordReader.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Documentation/Planning/Decisions/ADR-0099-miller-json-reader-and-writer-follow-measured-mlr.md, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/ArithmeticDispositions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/BinaryDispositionTable.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/UnaryDispositionTable.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/BitwiseFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic/MultiplicativeFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/MathDispositions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/ComparisonFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/NullComparison.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MillerCollation.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/NullOperandTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-238 — Give Miller values a null kind for JSON null

## Goal

A JSON `null` read by Snip.Miller.Formats is a Miller value of its own null kind, printing `null` and named as mlr 6.24.0 names it, instead of the shared string `JsonNull.Value`.

## Context

BL-183 (ADR-0099) reads JSON `null` as one shared string value `JsonNull.Value` because `MillerValueKind` has no null. mlr 6.24.0 measured: `mlr --ijson --ojsonl put '$t=typeof($g)'` on `{"g":null}` gives `"t": "empty"`-style type naming that differs from a string (measure the exact name with the pinned binary before pinning it); DKVP prints `g=null`; JSON writes `null` unquoted, and `--jvquoteall` writes `"null"`. Add the kind in Snip.Miller.Records, have the JSON reader produce it and the JSON writer recognise it by kind, and drop `JsonNull` or make it return the new value.

## Acceptance criteria

- [x] `MillerValueKind` has a null kind whose type name matches mlr 6.24.0's `typeof` of a JSON null, measured with the pinned binary and pinned by a unit test.
- [x] The JSON reader gives that kind for `null`, and every existing JSON reader and writer unit test still passes unchanged.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Records.UnitLibrary,Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- The null kind and `MillerValue.Null` were already in Snip.Miller.Records (BL-191, ADR-0102), with a unit test; this run moved the JSON reader and writer onto them.
- Measured with mlr 6.24.0: `typeof` of a JSON null is `null`, of the string `"null"` it is `string`; DKVP, CSV, TSV, XTAB, PPRINT, Markdown and NIDX print `null`.
- `touches` widened to ADR-0099, whose `null` rule described the shared string value.
- `touches` widened to the DSL operator tables, comparisons and stats collation: none had a place for null, so once the reader gave the new kind, `$g + 1`, `abs($g)`, `$g == $g`, `$g <=> 1`, `min`, `sum` and `sort_collection` on a JSON null ended in an unhandled exception. They now give the answers measured on mlr 6.24.0 (NullOperandTests). BL-247 holds the library math functions, which are unchanged.
- The crash "IComparer.Compare() method returns inconsistent results" was the same gap: MillerCollation.Ranks had no null, and .NET reports an index error inside a sort that way. Percentile and median tests cover it.
- The one failure in the full fast run was fzf's five-second timing test on a loaded PC; it passed alone.
- Follow-ups: the typing, cast, dot and counting functions given null, and operators given bytes.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: ad0ddd5a f00c9c37 c30b4689.
- 2026-12-22: Doing -> Done. JSON null is read as MillerValue.Null, typed null, and the DSL operators, comparisons and sorting give mlr 6.24.0's answers for it

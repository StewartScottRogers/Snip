---
id: BL-663
title: Walk deeply nested values in snip data's DSL functions without a stack overflow
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-658]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerCollectionEquality.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/ComparisonFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MillerElementText.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerDeepValueDslDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-663 — Walk deeply nested values in snip data's DSL functions without a stack overflow

## Goal

No function, comparison or `print` of `snip data`'s DSL ends in .NET's stack overflow, which nothing can catch, on a value nested 100,000 deep.

## Context

Since BL-658 the JSON reader, the writers, copying and auto-flatten walk a nested value on the heap, so the DSL now receives values of any depth. Untrusted input reaches these walks, and through the API or the MCP server the crash ends the host. Measured in a Debug build on Windows with a field `a` of 20,000 nested arrays: `depth`, `leafcount`, `flatten`, `arrayify`, `==`, `distinct_count`, `string`, `splitax` and `print` overflow; assignment, `strlen`, `sort`, `.` and `<` do not. By reading the code, `json_stringify` (`MillerJsonEncoder`), `unflatten`, map equality, `MillerElementText` and the `MillerValueText` of Boolean, Conversion and HigherOrder recurse too, and so does `DslValueText.StopAtValueWithoutJson`. `MillerCollectionText` calls `json_stringify`, so `--no-auto-flatten` output is reached as well. `MillerJsonDecoder` is guarded, but answers error past 10,000 levels, or earlier when the stack is short, where mlr reads on. `JsonOpenCollection`, `JsonCollectionWriting`, `NestedValueCopier`, `FlatteningCollection` and `MapArrayifier` show ways to keep the open collections on the heap.

## Acceptance criteria

- [ ] Unit tests give each function and walk named in Context a value nested 100,000 deep (3,000 for multi-line text, which grows with the square of the depth) and get an answer.
- [ ] `MillerDeepValueDslDifferentialTests` compares them with mlr 6.24.0 on 5,000 nested arrays.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c18012d5 848bf22a 45a3a303.

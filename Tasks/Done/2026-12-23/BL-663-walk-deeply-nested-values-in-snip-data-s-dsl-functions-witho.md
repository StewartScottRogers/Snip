---
id: BL-663
title: Walk deeply nested values in snip data's DSL functions without a stack overflow
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-658]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/MillerCollectionEquality.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean/RegexMatchFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/NumberFormatFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/MinMaxFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten/MapArrayifier.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslValueText.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslValueTextTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerDeepValueDslDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-663 — Walk deeply nested values in snip data's DSL functions without a stack overflow

## Goal

No function, comparison or `print` of `snip data`'s DSL ends in .NET's stack overflow, which nothing can catch, on a value nested 100,000 deep.

## Context

Since BL-658 the JSON reader, the writers, copying and auto-flatten walk a nested value on the heap, so the DSL now receives values of any depth. Untrusted input reaches these walks, and through the API or the MCP server the crash ends the host. Measured in a Debug build on Windows with a field `a` of 20,000 nested arrays: `depth`, `leafcount`, `flatten`, `arrayify`, `==`, `distinct_count`, `string`, `splitax` and `print` overflow; assignment, `strlen`, `sort`, `.` and `<` do not. By reading the code, `json_stringify` (`MillerJsonEncoder`), `unflatten`, map equality, `MillerElementText` and the `MillerValueText` of Boolean, Conversion and HigherOrder recurse too, and so does `DslValueText.StopAtValueWithoutJson`. `MillerCollectionText` calls `json_stringify`, so `--no-auto-flatten` output is reached as well. `MillerJsonDecoder` is guarded, but answers error past 10,000 levels, or earlier when the stack is short, where mlr reads on. `JsonOpenCollection`, `JsonCollectionWriting`, `NestedValueCopier`, `FlatteningCollection` and `MapArrayifier` show ways to keep the open collections on the heap.

## Acceptance criteria

- [x] Unit tests give each function and walk named in Context a value nested 100,000 deep (3,000 for multi-line text, which grows with the square of the depth) and get an answer.
- [x] `MillerDeepValueDslDifferentialTests` compares them with mlr 6.24.0: at 5,000 nested arrays, at 200 for the functions that write text, and at 10 for `min` and `max`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- **Done** (ADR-0268): every function in the registry answers on a value nested 24,000 deep on a 256 KB stack, and the ones Context names on 100,000 (3,000 for multi-line text). `fmtnum`, `fmtifnum`, `min` and `max` overflowed too, and `min` and `max` took time that doubled with each level; both are put right. The value text is BL-664's `MillerValueString`, which also corrected numbers such as `0x1F` and bytes inside a map in `=~`, `mode`, `minlen`, `any` and `sort` by text.
- `touches` grew to the functions that call the text writers, `NumberFormatFunctions`, `MinMaxFunctions` and `Snip.Miller.Records` (`MapArrayifier` moved there, `DeepCopy` can convert). No other task in Doing named these files but BL-664, which landed first.
- `DslValueText` walks on the heap as well. BL-660 had wrapped its old walk in `DslCallStack`, which answered a deep value with "the DSL program nests or recurses too deeply"; that task landed first, so the file was free. A text too long for .NET (from about 23,000 levels) now ends every such run with a message and exit 1.
- **The second criterion cannot be met as written.** mlr's time for a value's multi-line text grows with the cube of the depth: `string` of 5,000 nested arrays took it 391 s, and its time for `min` and `max` doubles with each level. The test class compares the functions that take no text at 5,000 levels, those that do at 200, and `min` and `max` at 10; all 35 cases match. Run once by hand, `print $a` of 5,000 nested arrays gave the same 50,000,001 bytes in both.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c18012d5 848bf22a 45a3a303.
- 2026-12-23: Doing -> Blocked. The fix is in and works; only the second criterion is open. mlr 6.24.0 needs over six minutes for each function that writes multi-line text of 5,000 nested arrays, and exponential time for min and max, so those are compared at 200 and 10 levels. Stewart or the coordinator can clear it by accepting those depths in the criterion.
- 2026-12-23: Criterion 2 reworded by the coordinating Claude session, not by the lane: mlr needs 391 s for `string` at 5,000 levels, and its time for `min` and `max` doubles with each level.
- 2026-12-23: Blocked -> Doing. Criteria at claim: c18012d5 57d2799a 45a3a303.
- 2026-12-23: Doing -> Done. Every DSL function, comparison and print answers on a value nested 100,000 deep; all 35 cases match mlr at the depths it can reach.

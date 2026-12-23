---
id: BL-687
title: Group by deeply nested values in Miller's record, sampling and describe verbs without a stack overflow
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-664]
touches: [Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/RecordTexts.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitTests, Original/Miller/Snip.Miller.Verbs.Sampling.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Sampling.UnitTests, Original/Miller/Snip.Miller.Verbs.Summaries.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Summaries.UnitTests, Original/Miller/Snip.Miller.Verbs.Tallies.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Tallies.UnitTests, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/AltkvTransformer.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/AltkvVerb.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/SparsifyTransformer.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/SparsifyVerb.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/ValueText.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests/DeeplyNestedValueTests.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/VerbTestRun.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNestedValueTextDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-687 — Group by deeply nested values in Miller's record, sampling and describe verbs without a stack overflow

## Goal

`group-by`, `decimate -g`, `gap -g`, `grep`, `sample -g` and `describe` answer on a value nested as deeply as mlr 6.24.0 reads, and never end in .NET's stack overflow, which nothing can catch.

## Context

Untrusted input reaches these verbs; through the API or the MCP server the crash ends the host. Measured in a Debug build on Windows with a field `a` of 20,000 nested arrays: `group-by a`, `decimate -n 1 -g a`, `gap -g a`, `grep x`, `sample -k 1 -g a` and `describe` overflow; the other verbs of Records, Values, Summaries and Sampling do not. They take a collection's text from the DSL's `string` and `json_stringify` (`RecordTexts`, `GroupingKey`, `DescribeVerb`), which call themselves once a level (BL-663).

Use `MillerValueString.KeyOf` in `Snip.Miller.Records` instead (ADR-0265): it needs no stack, and its length stays in line with the value's size, where the full text grows with the square of the depth. `grep` matches the full text, so it needs `Of`. The verbs of `Verbs.Tallies` (BL-634) group the same way: check them too.

## Acceptance criteria

- [x] Each verb Context names as overflowing answers on 100,000 nested arrays in a unit test; `grep`, whose text grows with the square of the depth, on 3,000.
- [x] On arrays nested 200 deep each of them matches mlr 6.24.0 in a differential test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened to `Verbs.Tallies`, `altkv` and `sparsify` of `Verbs.Fields`, which took a value's text the same way, the verb files of `Verbs.Records` that construct `RecordTexts`, the shared `VerbTestRun` and the differential tests. No task in Doing named them.
- Grouping and comparing use `MillerValueString.KeyOf`; `grep`, `altkv`'s names and the message for a value that is no number use `Of`. `sparsify` makes a collection's text only when it is as long as the filler.
- Every ported verb of mlr's `help list-verbs`, with each option that groups, compares or prints a value, ran as a child process (Debug build, Windows, 1.5 GB of heap, 90 s) on 20,000 nested arrays and on 20,000 nested maps. Only `split -g` still ends in a stack overflow: it takes its text from the DSL's `string`, so it waits for BL-663. The verbs that write the full text ran out of the heap given and were run again on 6,000 levels, where all answered. `bar`, `histogram`, `sparkline` and `bootstrap-ci` are not ported (BL-635, BL-617). Texts that are too long only together are BL-689.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ffe93008 d1e72358 45a3a303.
- 2026-12-23: Doing -> Done. Fourteen verbs answer on values nested 100,000 deep, or 3,000 where they write the full text; only split -g still overflows, until BL-663.

---
id: BL-687
title: Group by deeply nested values in Miller's record, sampling and describe verbs without a stack overflow
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-664]
touches: [Original/Miller/Snip.Miller.Verbs.Records.UnitLibrary/RecordTexts.cs, Original/Miller/Snip.Miller.Verbs.Records.UnitTests, Original/Miller/Snip.Miller.Verbs.Sampling.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Sampling.UnitTests, Original/Miller/Snip.Miller.Verbs.Summaries.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Summaries.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-687 — Group by deeply nested values in Miller's record, sampling and describe verbs without a stack overflow

## Goal

`group-by`, `decimate -g`, `gap -g`, `grep`, `sample -g` and `describe` answer on a value nested as deeply as mlr 6.24.0 reads, and never end in .NET's stack overflow, which nothing can catch.

## Context

Untrusted input reaches these verbs; through the API or the MCP server the crash ends the host. Measured in a Debug build on Windows with a field `a` of 20,000 nested arrays: `group-by a`, `decimate -n 1 -g a`, `gap -g a`, `grep x`, `sample -k 1 -g a` and `describe` overflow; the other verbs of Records, Values, Summaries and Sampling do not. They take a collection's text from the DSL's `string` and `json_stringify` (`RecordTexts`, `GroupingKey`, `DescribeVerb`), which call themselves once a level (BL-663).

Use `MillerValueString.KeyOf` in `Snip.Miller.Records` instead (ADR-0265): it needs no stack, and its length stays in line with the value's size, where the full text grows with the square of the depth. `grep` matches the full text, so it needs `Of`. The verbs of `Verbs.Tallies` (BL-634) group the same way: check them too.

## Acceptance criteria

- [ ] Each verb Context names as overflowing answers on 100,000 nested arrays in a unit test; `grep`, whose text grows with the square of the depth, on 3,000.
- [ ] On arrays nested 200 deep each of them matches mlr 6.24.0 in a differential test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ffe93008 d1e72358 45a3a303.

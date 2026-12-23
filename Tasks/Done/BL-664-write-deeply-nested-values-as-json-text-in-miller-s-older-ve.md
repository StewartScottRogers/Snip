---
id: BL-664
title: Write deeply nested values as JSON text in Miller's older verbs without a stack overflow
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-658]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests, Original/Miller/Snip.Miller.Verbs.Join.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Join.UnitTests, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/MillerJsonText.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/RecordText.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/CountDistinct, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats1, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats2, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Values/MillerValueText.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Values/RecordSelection.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNestedValueTextDifferentialTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-664 — Write deeply nested values as JSON text in Miller's older verbs without a stack overflow

## Goal

The verbs that turn a map or an array into JSON text answer on a value nested as deeply as mlr 6.24.0 reads, and never end in .NET's stack overflow, which nothing can catch.

## Context

Since BL-658 the JSON reader reads a value of any depth, and untrusted input reaches these verbs; through the API or the MCP server the crash ends the host. Measured in a Debug build on Windows with a field `a` of 20,000 nested arrays: `count-distinct -f a` (with `-u` too), `uniq -a`, `uniq -g a`, `top -f a`, `stats1 -a mode -f a`, `sort -f a`, `join -j a` and `nest` (`--ivar` and `--explode --values`) overflow; `fill-down`, `cut -r`, `step`, `merge-fields`, `sec2gmt` and `reshape` do not. BL-655 changes the same libraries. `JsonCollectionWriting` in `Snip.Miller.Formats` shows a way to keep the open collections on the heap, but a verb library may not reference it (ADR-0233).

## Acceptance criteria

- [x] Unit tests give each of the four text writers a value nested 3,000 deep where the text is multi-line and 100,000 deep where it is one line, and get the text.
- [x] Each verb Context names as overflowing, on 20,000 nested arrays, exits as mlr 6.24.0 does, noted here.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- The four writers are now one, `MillerValueString` in `Snip.Miller.Records` (ADR-0265), so `touches` grew to that library, the callers of the four and `MillerRecordStream`, which reports a text too long for .NET. No other task in Doing named these files. The first criterion is met by the one writer's tests, and by a deep value through each of the four libraries.
- mlr 6.24.0 on nested arrays: `uniq -g a` takes 1.2 s at 400 levels and 22.5 s at 800; at 3,000 `uniq -a`, `uniq -g`, `uniq -x`, `top -g` and `stats1 -a mode` were stopped after 30 s without an answer. So its exit code at 20,000 cannot be observed, except for `top -f`, which exits 0 at 3,000. At 200 levels, exit code, output and the first line of standard error of all 36 command lines tried are the same in snip as in mlr (exit 0 for every verb Context names).
- snip on 20,000 nested arrays, Debug build: every verb Context names exits 0, in about a second, except the two whose output is the 800 MB text: `stats1 -a mode` 42 s and `nest --ivar` 44 s, at 4.7 GB of memory. On 100,000, `uniq -g` and `join` exit 0; `nest` and `mode` exit 1 with a message, since .NET has no string of 20 billion characters.
- Also put right, measured: Basic's verbs grouped and ordered collections by compact JSON, and Reshape and Stats wrote `0x1F` in a collection where mlr writes `31`. 34 command lines over small nested values all match mlr now; before, 26 differed (part of them only by BL-668's quoting).
- Filed: BL-667 (verbs of the newer libraries that overflow) and BL-668 (bytes in JSON output).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 70fef862 7ebea5a0 45a3a303.
- 2026-12-23: Doing -> Done. One writer in Snip.Miller.Records gives a value's text without recursion; every verb named answers on 20,000 levels.

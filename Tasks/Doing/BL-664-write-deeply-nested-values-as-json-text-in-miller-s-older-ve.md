---
id: BL-664
title: Write deeply nested values as JSON text in Miller's older verbs without a stack overflow
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-658]
touches: [Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary/RecordValues.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests, Original/Miller/Snip.Miller.Verbs.Join.UnitLibrary/JoinValueText.cs, Original/Miller/Snip.Miller.Verbs.Join.UnitTests, Original/Miller/Snip.Miller.Verbs.Reshape.UnitLibrary/MillerJsonText.cs, Original/Miller/Snip.Miller.Verbs.Reshape.UnitTests, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Values/MillerValueText.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-664 — Write deeply nested values as JSON text in Miller's older verbs without a stack overflow

## Goal

The verbs that turn a map or an array into JSON text answer on a value nested as deeply as mlr 6.24.0 reads, and never end in .NET's stack overflow, which nothing can catch.

## Context

Since BL-658 the JSON reader reads a value of any depth, and untrusted input reaches these verbs; through the API or the MCP server the crash ends the host. Measured in a Debug build on Windows with a field `a` of 20,000 nested arrays: `count-distinct -f a` (with `-u` too), `uniq -a`, `uniq -g a`, `top -f a`, `stats1 -a mode -f a`, `sort -f a`, `join -j a` and `nest` (`--ivar` and `--explode --values`) overflow; `fill-down`, `cut -r`, `step`, `merge-fields`, `sec2gmt` and `reshape` do not. BL-655 changes the same libraries. `JsonCollectionWriting` in `Snip.Miller.Formats` shows a way to keep the open collections on the heap, but a verb library may not reference it (ADR-0233).

## Acceptance criteria

- [ ] Unit tests give each of the four text writers a value nested 3,000 deep where the text is multi-line and 100,000 deep where it is one line, and get the text.
- [ ] Each verb Context names as overflowing, on 20,000 nested arrays, exits as mlr 6.24.0 does, noted here.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 70fef862 7ebea5a0 45a3a303.

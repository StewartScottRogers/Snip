---
id: BL-979
title: Add to an array or object with + in snip json without copying it all each time
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-948, BL-949]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs, Original/Jq/Snip.Jq.Json.UnitLibrary/Values, Original/Jq/Snip.Jq.Json.UnitTests/Values]
requirement: none
created: 2026-12-26
completed:
---
# BL-979 — Add to an array or object with + in snip json without copying it all each time

## Goal

`reduce range(N) as $i ({}; . + {($i|tostring): $i})` and `reduce ... ([]; . + [$i])` in `snip json` take a few seconds at most for 100,000, as jq-1.8.2 does.

## Context

Found in BL-949, and not changed by it. Measured on 2026-12-26 with a Release build and N = 30,000: 24 s for the array, 371 s for the object, on a busy computer. `JqArithmetic` copies the whole left side for each `+` (also `add`, which is such a reduce). `JqArray.With` and `JqObject.With` (ADR-0478) give a changed copy that shares what did not change; use them when the right side is short beside the left.

## Acceptance criteria

- [ ] Both programs above with N = 100,000 take less than 10 s with a Release build on an idle computer; the figures are in Notes.
- [ ] A unit test shows that the left side of `+` is unchanged wherever the program still refers to it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: c2b86b7d 3685ed6b a5ce72dc.

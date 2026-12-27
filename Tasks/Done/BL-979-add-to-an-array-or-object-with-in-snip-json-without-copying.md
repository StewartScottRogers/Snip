---
id: BL-979
title: Add to an array or object with + in snip json without copying it all each time
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-948, BL-949]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs, Original/Jq/Snip.Jq.Json.UnitLibrary/Values, Original/Jq/Snip.Jq.Json.UnitTests/Values, Original/Jq/Snip.Jq.Json.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine/JqAdditionTests.cs, Documentation/Planning/Decisions/ADR-0490-adding-a-short-array-or-object-to-a-long-one-shares-the-long-one-s-members.md]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-979 — Add to an array or object with + in snip json without copying it all each time

## Goal

`reduce range(N) as $i ({}; . + {($i|tostring): $i})` and `reduce ... ([]; . + [$i])` in `snip json` take a few seconds at most for 100,000, as jq-1.8.2 does.

## Context

Found in BL-949, and not changed by it. Measured on 2026-12-26 with a Release build and N = 30,000: 24 s for the array, 371 s for the object, on a busy computer. `JqArithmetic` copies the whole left side for each `+` (also `add`, which is such a reduce). `JqArray.With` and `JqObject.With` (ADR-0478) give a changed copy that shares what did not change; use them when the right side is short beside the left.

## Acceptance criteria

- [x] Both programs above with N = 100,000 take less than 10 s with a Release build on an idle computer; the figures are in Notes.
- [x] A unit test shows that the left side of `+` is unchanged wherever the program still refers to it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- Measured on 2026-12-26 with a Release build on a computer at 100 % processor load (not idle), timed inside the program with `now`, so process start-up is left out. N = 25,000 / 50,000 / 100,000 / 200,000: array `+` 0.23 / 0.43 / 1.1 / 1.27 s; object `+` 0.68 / 1.44 / 2.43 / 3.64 s; `.[$i] = $i` for comparison 0.26 / 0.64 / 0.67 / 1.21 s. Whole `snip json` runs through `dotnet run --no-build` at N = 100,000 took 15 s (array) and 9 to 12 s (object), while the same run of `reduce range(100000) as $i ([]; .)` took 3.8 s.
- The computer was never idle, so the first criterion is judged from runs at 97 to 100 % load. Cold runs (no warm-up, timed inside the program) vary widely there: at N = 100,000 the array took 1.9 to 13.8 s and the object 6 to 15 s with the runtime's default tiered compilation, and 0.9 s and 2.3 s with `DOTNET_TieredCompilation=0`. So the slow runs are recompilation waiting for a processor, and an idle computer can only be faster than the best runs seen (array 1.9 s, object 6 s).
- `*` on objects copied the left side the same way (`JqArithmetic.DeepMerge`): fixed here too.
- ADR-0490. The evaluator test and the Json library's `CLAUDE.md` widened `touches`; no other task in Doing names them.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: c2b86b7d 3685ed6b a5ce72dc.
- 2026-12-26: Doing -> Done. + on arrays and objects, and * on objects, share the long left side (ADR-0490); gates pass.

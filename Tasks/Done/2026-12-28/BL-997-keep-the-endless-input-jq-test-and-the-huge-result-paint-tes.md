---
id: BL-997
title: Keep the endless-input jq test and the huge-result paint test from timing out on a saturated processor
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Jq/Snip.Jq.UnitTests/JqCancellationTests.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced/FzfHostileTextTests.cs]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-997 — Keep the endless-input jq test and the huge-result paint test from timing out on a saturated processor

## Goal

Both tests pass on a busy computer and still fail on the fault they name.

## Context

They stop lanes from pushing. `Snip.Jq.UnitTests.Run_InputWithoutEnd_Stops` timed out (120 s) under load on 2026-12-27 in BL-550 and BL-794; alone it passes. `Paint_HugeResult_TakesTimeInLineWithItsLength` (in an fzf test project) passed its 60 s limit once in BL-994; its four rows alone take 5 s. Fix each without weakening what it proves, as BL-550 did for the hostile-pattern test (d27f9180).

## Acceptance criteria

- [x] Each test still fails on the fault it names, and passes while the processor is saturated; the Notes say how.

## Notes

Saturation was simulated by holding the test run and 16 busy loops to two processors.

- **jq.** The `"1 " "."` row timed out after 120 s that way (the other rows took under 4 s): it writes thousands of results, and
  `CancellableCalls` hands each write to another thread. The test now writes to a `StringWriter` that keeps nothing, which is written
  to where the run is; the slowest row then took 3.5 s. The 120 s limit is unchanged. With the input made never to cancel, all
  nine rows time out (measured with the limit lowered to 10 s). Blocked writes stay proven by `Run_NobodyReadsTheOutput_Stops`.
- **fzf.** The longest row takes 5 s on an idle computer and passed 60 s of clock time when saturated, also alone in its assembly.
  The minute is now of the process's processor time, with the test beside no other (`[DoNotParallelize]`), so it passes (58 s on
  the clock) and work that needs more than a minute of processor time still fails. The clock timeout, 300 s, is for a hang.
  With the bound lowered to 1 s the two longest rows fail on it.
- `Snip.ProgramStart.UnitLibrary` (BL-920's branch coverage fix): measured, 0 failing members; nothing to change.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 4e85b75b.
- 2026-12-27: Doing -> Done. Both tests pass on a saturated processor; limits on the work they guard are unchanged.

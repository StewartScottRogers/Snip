---
id: BL-985
title: Find why tee -p in snip data waited for a command that system had started on Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSystemBesideTeeTests.cs, Documentation/Planning/Decisions/ADR-0508-snip-data-waits-for-no-thread-of-the-pool-while-a-command-runs.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-985 — Find why tee -p in snip data waited for a command that system had started on Windows

## Goal

`snip data` on Windows never waits in `tee -p` for a program that `system` started.

## Context

Integration run 52085883646 at 01e831ec, Windows: `Run_SystemStartsCommandsMeanwhile_TeeStartsItsCommandAndDoesNotWaitForThem` took 24.2 s in its longest run, over its limit. It passed at df1094e7 with the same code. BL-945 fixed a fault nearby (a handle inherited by a program started at the same time). Decide whether snip waited or the runner was only slow, and say how you know.

## Acceptance criteria

- [x] The Notes name the cause with evidence; a fault in snip has a fix and a test that fails without it, and a slow runner has a test that no longer depends on its speed, without a higher limit hiding a real wait.

## Notes

**snip waited; the runner being slow was not the cause (ADR-0508).** It waited for a thread of the pool, not for a handle a `system` command held: each
`system` held a pool thread (`ReadToEndAsync` of its standard error), and the timer that lets go of the `tee -p` pipe after a second runs on the pool.

Evidence, all measured on Windows with `DOTNET_PROCESSOR_COUNT=4`, as the runner has four processors:

- The old test failed with a longest run of 69.2 s, and in two of three later runs with 20.6 s.
- With the old code logged: a write to the gone command took 20,641 ms, the 1,000 ms timer fired after 20,641 ms, and the pool stood at 21 threads.
- With the fix the longest run of the same test was 1.4 s, with all 200 `system` commands still running.

The CI log gives only 24.2 s; that the same fault made it is inferred from this. A pipe held by a `ping -n 31` would have taken at least 30 s.

Both new tests in `MillerSystemBesideTeeTests` hold the pool's threads to a limit, so they do not depend on speed; both failed against the old
`MillerProcesses.cs`. The old test and its limit are unchanged.

`Snip.Conformance.Miller.IntegrationTests`: 3,089 passed, 39 skipped, 1 failed, `Data_JoinsLeftFileEndsInAnError_MatchesMlr`, the race of BL-984;
it passed when run again by itself.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 1d7c3440.
- 2026-12-27: Doing -> Done. snip waited for a pool thread that system held; fixed (ADR-0508).

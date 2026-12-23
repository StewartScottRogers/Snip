---
id: BL-553
title: Stop snip fuzzy loading forever when a candidate falls due between two reads
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Source.UnitLibrary/Reading/FzfStreamSource.cs, Original/Fzf/Snip.Fzf.Source.UnitTests/Reading/FzfStreamSourceTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfStreamCandidates.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfStreamCandidatesTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-553 — Stop snip fuzzy loading forever when a candidate falls due between two reads

## Goal

`snip fuzzy` always shows the candidates it has read, however slowly the machine runs it, and a failed read ends the loading instead of hiding.

## Context

Found by BL-385: about 1 in 200 runs of `snip fuzzy < file` on a loaded Linux machine shows `0/0` and a turning spinner for ever, though it has read the whole file; fzf 0.76.0 never does. Measured in the `mcr.microsoft.com/dotnet/sdk:10.0.405` container with 16 finders at a time under `script`; a dump of a hung process held an `ArgumentOutOfRangeException` thrown from `FzfStreamSource.ReadToEndAsync`.

- `FzfStreamSource.ReadAsync` calls `Task.Delay(TimeLeft(), ...)`. `PublishWhenDue` has just seen time left, but when the publish interval passes before `ReadAsync` reads the clock again, `TimeLeft()` is negative and `Task.Delay` throws. With the wait clamped to zero, in a container copy only, about 2,270 finders in a row showed their candidates.
- The failure stays hidden: `FzfStreamCandidates.RunAsync` catches only `IOException` and never completes its `updates` channel on another failure, and `FzfCandidateFeed.ReadAsync` awaits the run only after that channel ends.

## Acceptance criteria

- [x] A test in `FzfStreamSourceTests` whose clock passes the publish interval between a read and the next, unfinished one gets every record; it fails before the fix.
- [x] A test in `FzfStreamCandidatesTests` shows that a failure other than `IOException` completes `Updates` with that failure, so it reaches the finder.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.
- [x] `FzfDefaultScreenTests` passes 40 times in a row on Linux with `SNIP_UPSTREAM_FZF` set (a container will do; BL-385's Notes say how).

## Notes

- `FzfStreamSource.TimeLeft` is never negative; `FzfStreamCandidates.RunAsync` completes `Updates` with any failure but an `IOException` and throws it. Cancellation now completes `Updates` too.
- Both new tests failed before the fix: the first with the `ArgumentOutOfRangeException` of the hung process, the second by its time limit, as `Updates` never completed.
- Linux: 40 of 40 runs of `FzfDefaultScreenTests` passed, 26 tests each and none skipped, with fzf 0.76.0 in a `mcr.microsoft.com/dotnet/sdk:10.0.405` container limited to 4 processors, the worktree mounted read-only and copied inside.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 8c7ad638 c5c7a1b2 80cb57f3 00061763.
- 2026-12-22: Doing -> Done. snip fuzzy shows every candidate it reads however slowly it runs, and a failed read reaches the finder

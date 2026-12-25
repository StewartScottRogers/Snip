---
id: BL-961
title: End a cancelled command of snip fuzzy with the cancellation every time
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Process.IntegrationTests]
requirement: none
created: 2026-12-25
completed:
---
# BL-961 — End a cancelled command of snip fuzzy with the cancellation every time

## Goal

A command that `snip fuzzy` runs and that is cancelled always ends its call with `OperationCanceledException`, whenever the cancellation comes.

## Context

Integration run 51753535307 at 070d96a0, Windows: `RunAsync_CancelledAfterItsReaderStoppedReading_EndsTheCommandThatStillPrints (False)` failed after 11 s
with "Expected exception of type OperationCanceledException (or derived) but no exception was thrown". A run past the time limit would have thrown
`TimeoutException`, so `SystemProcessRunner.RunAsync` returned a result although it had been cancelled. The test and the code it covers came with 3254160b (2026-12-24),
and the commits since the last passing run change nothing in `Original/Fzf`. The cause is not known; a race between killing the command and seeing it exit is a guess.
The job stays green with a failed test, but a merge to `master` needs a log without one. Start at `SystemProcessRunner` in `Snip.Fzf.Process.UnitLibrary`.

## Acceptance criteria

- [ ] The Notes say what let the call return a result, shown by a test or a program that makes it happen on purpose.
- [ ] A test pins the cancellation for that order of events; the existing test is not retried, skipped or given more time.
- [ ] The test passes in at least 100 runs in a row on Windows, some of them on a busy machine, and on Linux.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for each library changed.

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: efc86e31 94166bb3 52b031e1 f754234f.

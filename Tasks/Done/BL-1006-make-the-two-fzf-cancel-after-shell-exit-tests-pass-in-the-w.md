---
id: BL-1006
title: Make the two fzf cancel-after-shell-exit tests pass in the Windows integration job
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.IntegrationTests, Shared/ProgramStart]
requirement: none
created: 2026-12-28
completed: 2026-12-28
---
# BL-1006 — Make the two fzf cancel-after-shell-exit tests pass in the Windows integration job

## Goal

Cancelling `snip fuzzy` after its shell has exited behaves as the tests describe on the Windows integration runner.

## Context

Job 161635896492 of run 52267467910 (commit bad0bf6b) is green but both rows of `RunAsync_CancelledAfterTheShellExited_EndsWhatItStartedOnlyWhenTheShellLedAGroup` fail. Read its log. BL-1000 changed how fzf starts programs on Windows.

## Acceptance criteria

- [x] Both rows of `RunAsync_CancelledAfterTheShellExited_EndsWhatItStartedOnlyWhenTheShellLedAGroup` pass in the Windows Integration job, with nothing they check weakened.

## Notes

- The fault was in the test, not in snip: the shell printed the process IDs and exited, and the test then opened it by ID, which
  throws for an exited process. BL-1000 did not cause it: the Windows job of commit 39132109, before BL-1000, failed the same way.
- With a temporary 2 s delay before the test opens the shell, both rows and `RunAsync_Cancelled_LeavesAProgramThatHandlesTheBreakAsFzfDoes`
  failed with that exception on a local Windows run; with the fix and the same delay all six tests of the class passed.
- The shell that is to exit now waits until the test holds both processes. No assertion changed.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 9430085b.
- 2026-12-28: Doing -> Blocked. Fix pushed (a21104ec); waits for the Windows Integration job of that commit or later to show both rows passing, then tick the criterion and finish.
- 2026-12-28: Blocked -> Doing. Windows job 161749626231 passed; closing Criteria at claim: 9430085b.
- 2026-12-28: Doing -> Done. Both rows pass in Windows job 161749626231 of run 52301608045

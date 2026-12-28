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
completed:
---
# BL-1006 — Make the two fzf cancel-after-shell-exit tests pass in the Windows integration job

## Goal

Cancelling `snip fuzzy` after its shell has exited behaves as the tests describe on the Windows integration runner.

## Context

Job 161635896492 of run 52267467910 (commit bad0bf6b) is green but both rows of `RunAsync_CancelledAfterTheShellExited_EndsWhatItStartedOnlyWhenTheShellLedAGroup` fail. Read its log. BL-1000 changed how fzf starts programs on Windows.

## Acceptance criteria

- [ ] Both rows of `RunAsync_CancelledAfterTheShellExited_EndsWhatItStartedOnlyWhenTheShellLedAGroup` pass in the Windows Integration job, with nothing they check weakened.

## Notes

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: 9430085b.

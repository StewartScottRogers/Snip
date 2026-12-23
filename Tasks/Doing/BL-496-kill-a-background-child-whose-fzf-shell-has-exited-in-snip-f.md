---
id: BL-496
title: Kill a background child whose fzf shell has exited in Snip.Fzf.Process
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-496 — Kill a background child whose fzf shell has exited in Snip.Fzf.Process

## Goal

A process a preview or other cancelled fzf command left in the background ends with it, also when its shell has already exited.

## Context

Measured on the pinned fzf 0.76.0 in WSL on 2026-12-21: with `--preview 'sleep 985 & echo x'`, the `sleep` is gone once fzf exits, though its shell ended before. fzf starts the shell in a process group of its own and kills the group (`src/util/util_unix.go`, `KillCommand`; MIT, ADR-0003). `SystemProcessRunner.KillTree` calls `Process.Kill(entireProcessTree: true)`, which finds children through their parent, so a child whose parent has exited is not found and keeps running. This comes from how the BCL walks the tree; it was not measured on Snip. The requests that want a group of their own already say so (`FzfCommandLine.NewProcessGroup`).

## Acceptance criteria

- [ ] A test in WSL or on Linux starts `sh -c 'sleep 985 & echo x; sleep 985'` and one whose shell exits first through `SystemProcessRunner`, cancels them, and finds no `sleep` of theirs running; the measured result is noted here.
- [ ] The Process `CLAUDE.md` and the summary of `SystemProcessRunner`, which now say that killing the tree ends the same processes as fzf, say what is true.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

Found by BL-380. Stop only processes the test itself started, by their IDs.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: c2084087 fb970eba 889146ae.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-23: Backlog -> Doing. Criteria at claim: c2084087 fb970eba 889146ae.

---
id: BL-496
title: Kill a background child whose fzf shell has exited in Snip.Fzf.Process
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Process.IntegrationTests, Snip.slnx]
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

`touches` widened: the tests start real processes, so they are in the new `Snip.Fzf.Process.IntegrationTests` (and `Snip.slnx`). No task
in Doing touched those paths. The library's public surface is unchanged. How and why: ADR-0186.

Measured on 2026-12-22 in WSL (Ubuntu, .NET 10.0.12) with a Windows build of the tests: `sh -c 'sleep 985 & echo x; sleep 985'`,
`sh -c 'sleep 985 & echo x'` (the shell has exited when the run is cancelled) and `sh -c '(sleep 985 & sleep 985 & echo x) & exit 0'`.
After cancelling, no process carrying the run's own marker variable is left, while a `sleep 985` started separately and one of another run
through `SystemProcessRunner` keep running. With the old kill in place all three fail and leave their `sleep`s running.
Not run: macOS. On Windows nothing changed.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: c2084087 fb970eba 889146ae.

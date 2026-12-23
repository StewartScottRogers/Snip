---
id: BL-496
title: Kill a background child whose fzf shell has exited in Snip.Fzf.Process
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Process.IntegrationTests, Snip.slnx, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-496 — Kill a background child whose fzf shell has exited in Snip.Fzf.Process

## Goal

A process a preview or other cancelled fzf command left in the background ends with it, also when its shell has already exited.

## Context

Measured on the pinned fzf 0.76.0 in WSL on 2026-12-21: with `--preview 'sleep 985 & echo x'`, the `sleep` is gone once fzf exits, though its shell ended before. fzf starts the shell in a process group of its own and kills the group (`src/util/util_unix.go`, `KillCommand`; MIT, ADR-0003). `SystemProcessRunner.KillTree` calls `Process.Kill(entireProcessTree: true)`, which finds children through their parent, so a child whose parent has exited is not found and keeps running. This comes from how the BCL walks the tree; it was not measured on Snip. The requests that want a group of their own already say so (`FzfCommandLine.NewProcessGroup`).

## Acceptance criteria

- [x] A test in WSL or on Linux starts `sh -c 'sleep 985 & echo x; sleep 985'` and one whose shell exits first through `SystemProcessRunner`, cancels them, and finds no `sleep` of theirs running; the measured result is noted here.
- [x] The Process `CLAUDE.md` and the summary of `SystemProcessRunner`, which now say that killing the tree ends the same processes as fzf, say what is true.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Process.UnitLibrary` passes every gate.

## Notes

Found by BL-380. Stop only processes the test itself started, by their IDs.
- Design: ADR-0302. On Linux and macOS a request with `NewProcessGroup` is started with `posix_spawn` in a group of its own, and the
  group is killed only while its shell is unreaped.
- Widened `touches`: a test that starts a child process must live in an `IntegrationTests` project, so
  `Snip.Fzf.Process.IntegrationTests` is new (and its line in `Snip.slnx`); the ADR and its index row; and
  `Documentation/Product/Upstreams/Fzf.md`, which repeated the untrue statement. No other task in Doing named them.
- Measured on Linux (Docker, .NET SDK 10.0.405 image) on 2026-12-23, through `SystemProcessRunner`: after a cancel no `sleep` of
  either command runs, whether the shell still ran or had exited. Started without a group of its own, as before, the second case
  fails: its `sleep` still ran 30 seconds later.
- Measured the same day with the pinned fzf 0.76.0 and `snip fuzzy` on a pseudo-terminal, both the same: `sleep 985 & echo x` as a
  preview and as `FZF_DEFAULT_COMMAND` is gone after Escape; a child in a group of its own (`set -m`), and one a completed preview
  left with its output closed, go on running.
- Found and fixed: a cancelled read could end the run before the kill callback had begun, which dropped the kill.
- Filed: BL-741 (the finder hangs when started with `SIGCHLD` ignored, also without a preview), BL-740 (the same case on Windows).
- Not run on macOS here; the Integration tests workflow runs the new tests there.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: c2084087 fb970eba 889146ae.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-23: Backlog -> Doing. Criteria at claim: c2084087 fb970eba 889146ae.
- 2026-12-23: Doing -> Done. On Linux and macOS, cancelling a snip fuzzy command ends the background processes in its group, also when its shell has exited.

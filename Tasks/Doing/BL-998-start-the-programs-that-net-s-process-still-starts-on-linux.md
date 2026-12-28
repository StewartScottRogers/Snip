---
id: BL-998
title: Start the programs that .NET's Process still starts on Linux and macOS through UnixSpawn
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/ProgramStart, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Bat/Snip.Bat.UnitLibrary/Pager, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes]
requirement: none
created: 2026-12-27
completed:
---
# BL-998 — Start the programs that .NET's Process still starts on Linux and macOS through UnixSpawn

## Goal

On Linux and macOS a program that fd, bat, fzf or gdu starts sees as its own name what the upstream gives it, and nothing can take its place between the search and the start.

## Context

Part of BL-920, split for size. `Snip.ProgramStart.UnixSpawn` (ADR-0544) takes the file and `argv[0]` apart; fzf's process groups and gdu's detached starts use it already. Still on `Process`: fd's commands, bat's pager, fzf's children without a group of their own (also through `/bin/sh` for the terminal) and gdu's waited-for programs. Each needs pipes or the terminal's streams and a wait with `waitpid`, as Miller's `UnixCommandStart` does it.

## Acceptance criteria

- [ ] A program that fd, bat, fzf and gdu each start on Linux from a `PATH` directory that another directory comes before sees the same `argv[0]` as from the upstream.
- [ ] No port gives `Process.Start` a name without a directory off Windows.
- [ ] Each port keeps a unit test that a refused call starts nothing, and the Integration tests of the changed ports pass on Linux.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 85a49208 f6acb796 3755f167.

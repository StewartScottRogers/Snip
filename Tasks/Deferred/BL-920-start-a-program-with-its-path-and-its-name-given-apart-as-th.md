---
id: BL-920
title: Start a program with its path and its name given apart, as the upstreams do
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/ProgramStart, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Bat/Snip.Bat.UnitLibrary/Pager, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes]
requirement: none
created: 2026-12-24
completed:
---
# BL-920 — Start a program with its path and its name given apart, as the upstreams do

## Goal

A program that a port starts sees as its own name what the upstream gives it, whichever file of the name was found, and nothing can take its place between the search and the start.

## Context

ADR-0380 gives .NET the full path of the program found when the bare name could find another file, because `ProcessStartInfo` has one text for both the path and `argv[0]`. The program then sees the full path where fd, fzf and gdu give the name (bat gives the path it found, which may be relative). When the bare name is given, another process could still put a file of that name in the current directory just before the start. `CreateProcess` with an application name, and `posix_spawn` with a path, take the two apart: `UnixProcessSpawner` (fzf) and `UnixDetachedProcess` (gdu) already do off Windows. BL-769 is about sharing those two.

## Acceptance criteria

- [ ] A program that fd, bat, fzf and gdu each start on Windows and Linux from a quoted directory of `PATH` sees the same `argv[0]` as from the upstream.
- [ ] No port gives `Process.Start` a name without a directory.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.

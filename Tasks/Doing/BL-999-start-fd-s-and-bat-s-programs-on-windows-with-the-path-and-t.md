---
id: BL-999
title: Start fd's and bat's programs on Windows with the path and the name given apart
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/ProgramStart, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Bat/Snip.Bat.UnitLibrary/Pager]
requirement: none
created: 2026-12-27
completed:
---
# BL-999 — Start fd's and bat's programs on Windows with the path and the name given apart

## Goal

A program that fd or bat starts on Windows sees as its own name what the upstream gives it, and nothing can take its place between the search and the start.

## Context

Part of BL-920, split for size. `ProcessStartInfo` has one text for the file and the name (ADR-0380). Only `CreateProcessW` with an application name takes them apart; `WindowsCommandStart` in Miller calls it already, and Miller may not be referenced (ADR-0004). Put the launcher, with its pipes, in `Shared/ProgramStart` beside `UnixSpawn` (ADR-0544), asking `SideEffectGate`, and keep the quoting of arguments as `ProcessStartInfo` and `RustBatchFileCommandLine` do it.

## Acceptance criteria

- [ ] A program that fd and bat each start on Windows from a quoted directory of `PATH` sees the same `argv[0]` as from the upstream.
- [ ] Neither port gives `Process.Start` a name without a directory.
- [ ] A refused call starts nothing, with a unit test; hostile arguments reach the program as they are, with an integration test.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: e84ed8e1 7c738811 e03c4aa2.

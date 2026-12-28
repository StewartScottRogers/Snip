---
id: BL-1000
title: Start fzf's and gdu's programs on Windows with the path and the name given apart
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-999]
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes]
requirement: none
created: 2026-12-27
completed:
---
# BL-1000 — Start fzf's and gdu's programs on Windows with the path and the name given apart

## Goal

A program that fzf or gdu starts on Windows sees as its own name what the upstream gives it, and nothing can take its place between the search and the start.

## Context

Part of BL-920, split for size. Uses the shared Windows launcher that BL-999 adds to `Shared/ProgramStart`. fzf also needs `CREATE_NEW_PROCESS_GROUP` and its raw `cmd` command line.

## Acceptance criteria

- [ ] A program that fzf and gdu each start on Windows from a quoted directory of `PATH` sees the same `argv[0]` as from the upstream.
- [ ] Neither port gives `Process.Start` a name without a directory.
- [ ] `Snip.Fzf.Process.IntegrationTests` pass on Windows.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: ba97f9c4 7c738811 9191e26c.

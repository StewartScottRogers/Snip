---
id: BL-1003
title: Start rg's programs on Windows with the path and the name given apart
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing]
requirement: none
created: 2026-12-27
completed:
---
# BL-1003 — Start rg's programs on Windows with the path and the name given apart

## Goal

A program that `snip search` starts on Windows sees as its own name what rg gives it, and nothing can take its place between the search and the start.

## Context

The rest of BL-920 after BL-999 and BL-1000 (ADR-0557, ADR-0567): `RipgrepProcessStart` alone still gives `Process.Start` a `ProgramStartName`, which can be a bare name. `Snip.ProgramStart.WindowsSpawn` takes the file and the command line apart. Measure what rg gives `--pre` and a `-z` program first.

## Acceptance criteria

- [ ] A program that rg starts on Windows from a quoted directory of `PATH` sees the same command line as from the pinned rg.
- [ ] No port gives `Process.Start` a name without a directory.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep deferred tasks in the backlog; BL-920 waits on this one
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8bb37335 dc5384f9.

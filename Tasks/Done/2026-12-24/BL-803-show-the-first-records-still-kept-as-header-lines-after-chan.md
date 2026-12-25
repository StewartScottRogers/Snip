---
id: BL-803
title: Show the first records still kept as header lines after change-with-nth when --tail dropped the old ones
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Items/FzfItemStore.cs, Original/Fzf/Snip.Fzf.Session.UnitTests/Items/FzfItemStoreTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-803 — Show the first records still kept as header lines after change-with-nth when --tail dropped the old ones

## Goal

After `change-with-nth`, `snip fuzzy --header-lines=N --tail=M` shows as its header the first records it still has, as the pinned fzf 0.76.0 does.

## Context

Found by BL-594. fzf is MIT (ADR-0049). Measured on 2026-12-23 with fzf 0.76.0 (linux_amd64) on a pseudo-terminal of 10 rows by 40 columns: the five lines `h one`, `a two`, `b three`, `c four`, `d five` with `--ansi --tail=2 --header-lines=1 --with-nth=1 --bind='x:change-with-nth(2|1..)'` show, once `x` is typed, the header `four` and the item `five`. `snip fuzzy` shows the header `one`. fzf keeps header lines and candidates in one list, from which `--tail` drops the oldest (`ChunkList.Snapshot` in `src/chunklist.go`); `FzfItemStore` keeps the header apart for good. Measure first whether the header also changes without `change-with-nth`, for example when more records arrive.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only --tail with --header-lines and change-with-nth shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A test in `Snip.Fzf.Session.UnitTests/Items/FzfItemStoreTests.cs` pins the header and candidates of the measurement above after `Change` with another `--with-nth`.
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary` passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only --tail with --header-lines and change-with-nth shows it.

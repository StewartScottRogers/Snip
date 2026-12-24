---
id: BL-606
title: Order more than twelve tied files in snip disk --top as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Analysis.UnitLibrary, Original/Gdu/Snip.Gdu.Analysis.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-606 — Order more than twelve tied files in snip disk --top as gdu does

## Goal

snip disk -t <n> lists files of equal size in the order gdu 6.0.0 gives them.

## Context

Measured in BL-279, with and without archives: snip disk -npa -t 12 matched the pinned gdu on eight directories each holding a 3,000 byte file, while -t 15 and -t 50 listed the tied files in another order. gdu sorts its top list with Go's unstable sort, which is an insertion sort up to twelve items and pdqsort above; that is an inference from the threshold, so confirm it in gdu's source. BL-274 ports the same algorithm for Miller: share one port in Shared/ (ADR-0004). gdu's own order may also depend on its parallel scan: run gdu repeatedly, and with --sequential, before pinning any order.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the order of files of equal size differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The task's Notes record whether gdu's order of tied files is the same in repeated runs, with and without --sequential.
- Where it is, a differential test of -t with more than twelve tied files matches the pinned gdu.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the order of files of equal size differs.

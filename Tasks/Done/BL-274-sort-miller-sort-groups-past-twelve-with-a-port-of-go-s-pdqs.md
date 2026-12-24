---
id: BL-274
title: Sort Miller sort groups past twelve with a port of Go's pdqsort
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-169]
touches: [Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary/SortTransformer.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary/GoSort.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests/SortVerbTests.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests/GoSortTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-274 — Sort Miller sort groups past twelve with a port of Go's pdqsort

## Goal

mlr sort with more than twelve groups whose keys tie (-c, -n) or that -t orders inconsistently gives mlr 6.24.0's record order, because SortTransformer sorts groups with a port of Go's sort.Slice (pdqsort_func) instead of a stable sort.

## Context

ADR-0124 (BL-169): SortTransformer reproduces Go's insertion sort for twelve or fewer groups and sorts more stably, so ties past twelve groups can come out in a different order from mlr. Go is BSD-3-Clause (Copyright The Go Authors): record that licence before reading src/sort/zsortfunc.go and slice.go at the Go release mlr 6.24.0 was built with. Measure the pinned mlr on fixtures with 13 to 100 groups that tie under -c and -nf before pinning orders. BCL only.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- 2026-12-23 (BL-617): the port of Go's sort now is `GoSliceSort` in `Snip.Miller.Records`, which `Snip.Miller.Verbs.Basic` references. Call it; do not port it again as `GoSort.cs`.

Closed by BL-928 without building it, by the rule of ADR-0395: only the order of groups that compare as equal differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- SortVerbTests pins, from the pinned mlr 6.24.0, the record order of sort -c, sort -nf and sort -t over inputs of at least 13, 50 and 100 groups with ties, and the tests pass.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Basic.UnitLibrary passes every gate.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the order of groups that compare as equal differs.

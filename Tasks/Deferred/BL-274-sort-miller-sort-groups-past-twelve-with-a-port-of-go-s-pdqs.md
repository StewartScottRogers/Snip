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
completed:
---
# BL-274 — Sort Miller sort groups past twelve with a port of Go's pdqsort

## Goal

mlr sort with more than twelve groups whose keys tie (-c, -n) or that -t orders inconsistently gives mlr 6.24.0's record order, because SortTransformer sorts groups with a port of Go's sort.Slice (pdqsort_func) instead of a stable sort.

## Context

ADR-0124 (BL-169): SortTransformer reproduces Go's insertion sort for twelve or fewer groups and sorts more stably, so ties past twelve groups can come out in a different order from mlr. Go is BSD-3-Clause (Copyright The Go Authors): record that licence before reading src/sort/zsortfunc.go and slice.go at the Go release mlr 6.24.0 was built with. Measure the pinned mlr on fixtures with 13 to 100 groups that tie under -c and -nf before pinning orders. BCL only.

## Acceptance criteria

- [ ] SortVerbTests pins, from the pinned mlr 6.24.0, the record order of sort -c, sort -nf and sort -t over inputs of at least 13, 50 and 100 groups with ties, and the tests pass.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Basic.UnitLibrary passes every gate.

## Notes

- 2026-12-23 (BL-617): the port of Go's sort now is `GoSliceSort` in `Snip.Miller.Records`, which `Snip.Miller.Verbs.Basic` references. Call it; do not port it again as `GoSort.cs`.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.

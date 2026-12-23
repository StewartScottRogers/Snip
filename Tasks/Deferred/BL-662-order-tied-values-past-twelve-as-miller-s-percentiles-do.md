---
id: BL-662
title: Order tied values past twelve as Miller's percentiles do
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-274]
touches: [Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats1/PercentileKeeper.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests/Stats1/Stats1StatisticTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-662 — Order tied values past twelve as Miller's percentiles do

## Goal

`stats1`, `merge-fields` and `summary` give the percentile whose text mlr 6.24.0 gives when more than twelve values hold ones that are equal but written differently (`1`, `1.0`, `1.00`).

## Context

Found by BL-615. mlr sorts the values with Go's `sort.Slice`, which is not stable past twelve; `PercentileKeeper` sorts stably. Measured: 30 times the records `x=1`, `x=1.0`, `x=1.00`, `x=2`, then `summary -a p25,median,p75` or `stats1 -a p25,median,p75 -f x`: mlr gives p25 `1.00`, snip `1`. BL-274 ports the algorithm into `Snip.Miller.Verbs.Basic`, which `Snip.Miller.Verbs.Stats` may not reference (ADR-0075): decide where a sort both use lives, and widen `touches` to match.

## Acceptance criteria

- [ ] On the records above, and on 13, 50 and 100 values with ties, `stats1 -a p25,median,p75` gives mlr 6.24.0's text, pinned in a unit test of `Snip.Miller.Verbs.Stats`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Stats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.

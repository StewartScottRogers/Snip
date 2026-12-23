---
id: BL-636
title: Open Miller's stats1 accumulators to other verb libraries
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats1/Stats1Statistic.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests/Stats1/Stats1StatisticTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-636 — Open Miller's stats1 accumulators to other verb libraries

## Goal

A verb outside `Snip.Miller.Verbs.Stats` can compute any stats1 statistic by name with the code `stats1` uses.

## Context

See ADR-0233. `summary` and `bootstrap-ci` compute the statistics `stats1 -a` names. Those accumulators (`Stats1AccumulatorFactory`, `PercentileKeeper`, `MillerMoments`) are internal, and a second copy would drift in the last digit. Add one public class, `Stats1Statistic`: whether a name is known (`mean`, `p25`, `median` and the rest), make one by name with or without interpolation, take a value, give the result. It wraps the factory and changes none of it. `MillerArithmetic` stays internal.

## Acceptance criteria

- [x] Unit tests make every statistic `stats1 --help` lists, plus `p25`, `median` and interpolated `p25`, through `Stats1Statistic` and get the values `stats1` gives for the same input.
- [x] An unknown name is reported as unknown, not thrown.
- [x] No existing file of `Snip.Miller.Verbs.Stats.UnitLibrary` changes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Stats.UnitLibrary passes every gate.

## Notes

- `Stats1Statistic.TryMake(name, interpolate, out statistic)`, `IsKnown(name)`, `Ingest(value)`, `Emit()`.
- It takes every value it is given. mlr's `summary` gives its accumulators empty values too (measured: `count` 10
  and `minlen` 0 where `stats1` gives 8 and 1), while `stats1` and `bootstrap-ci` leave them out first, so the caller decides.
- `bootstrap-ci`'s limits are percentiles of the resampled statistics: name them `p` and the number's round-trip text
  (`p2.5000000000000022` and `p1E-05` are tested).
- Expected values were measured from mlr 6.24.0.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f764bf4e 37980230 a731b21c c59d82ef.
- 2026-12-23: Doing -> Done. Stats1Statistic added; values match mlr 6.24.0, every quality gate passes.

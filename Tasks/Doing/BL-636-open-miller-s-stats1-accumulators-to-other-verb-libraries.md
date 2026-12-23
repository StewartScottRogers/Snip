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
completed:
---
# BL-636 — Open Miller's stats1 accumulators to other verb libraries

## Goal

A verb outside `Snip.Miller.Verbs.Stats` can compute any stats1 statistic by name with the code `stats1` uses.

## Context

See ADR-0233. `summary` and `bootstrap-ci` compute the statistics `stats1 -a` names. Those accumulators (`Stats1AccumulatorFactory`, `PercentileKeeper`, `MillerMoments`) are internal, and a second copy would drift in the last digit. Add one public class, `Stats1Statistic`: whether a name is known (`mean`, `p25`, `median` and the rest), make one by name with or without interpolation, take a value, give the result. It wraps the factory and changes none of it. `MillerArithmetic` stays internal.

## Acceptance criteria

- [ ] Unit tests make every statistic `stats1 --help` lists, plus `p25`, `median` and interpolated `p25`, through `Stats1Statistic` and get the values `stats1` gives for the same input.
- [ ] An unknown name is reported as unknown, not thrown.
- [ ] No existing file of `Snip.Miller.Verbs.Stats.UnitLibrary` changes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Stats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f764bf4e 37980230 a731b21c c59d82ef.

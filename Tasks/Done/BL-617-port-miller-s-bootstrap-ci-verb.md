---
id: BL-617
title: Port Miller's bootstrap-ci verb
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-636, BL-423]
touches: [Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitLibrary, Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerBootstrapCiDifferentialTests.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/GoSliceSort.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/GoSliceSorter.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Records.UnitTests/GoSliceSortTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/HigherOrder/HigherOrderPartsTests.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats1/PercentileKeeper.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests/Stats1/Stats1StatisticTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-617 — Port Miller's bootstrap-ci verb

## Goal

`bootstrap-ci` gives mlr 6.24.0's statistics and confidence limits, the same digits with `--seed`.

## Context

See ADR-0233: this library may reference `Snip.Miller.Verbs.Stats` for `Stats1Statistic`. Upstream: `pkg/transformers/bootstrap_ci.go`. The draws' order (by field, statistic, resample and group) decides every digit, so follow the source, and take them from the run's one random source.

Measured on `x=1` to `x=5`: `--seed 1 bootstrap-ci -f x` gives `x_mean=3,x_mean_lo=1.8,x_mean_hi=4.2`. `-a nosuch` gives `mlr bootstrap-ci: accumulator "nosuch" not found`, exit 1.

## Acceptance criteria

- [x] `--help`, each option, an unknown option, a missing value, `-n 0`, `-c 0` and `-c 1` match mlr 6.24.0 in `MillerBootstrapCiDifferentialTests`.
- [x] With `--seed 1`, `-a mean,median,p10,var -f x,y -g shape -n 200 -c 0.9`, with and without `-i`, matches mlr byte for byte.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.BootstrapCi.UnitLibrary passes every gate.

## Notes

- `touches` widened: a resample of equal values has a NaN skewness, which ends where Go's `sort.Slice` puts it, so the sort moved to `Snip.Miller.Records` and `PercentileKeeper` uses it. That also does BL-662. No other task in Doing named those files.
- BL-659 does not affect this verb: it draws only at the end of the stream.
- Not matched: an interpolated percentile between maps or arrays (BL-720). A run that is cancelled goes on, as with every Miller verb (BL-719).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-23: Deferred -> Backlog. BL-425 (Normal) cannot finish mlr -L without it, so it is raised from Low to Normal.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7509c49e 5514173b 2a97230a.
- 2026-12-23: Doing -> Done. bootstrap-ci matches mlr 6.24.0 in 53 differential cases; quality gates and affected tests pass.

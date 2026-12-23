---
id: BL-617
title: Port Miller's bootstrap-ci verb
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-636, BL-423]
touches: [Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitLibrary, Original/Miller/Snip.Miller.Verbs.BootstrapCi.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerBootstrapCiDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-617 — Port Miller's bootstrap-ci verb

## Goal

`bootstrap-ci` gives mlr 6.24.0's statistics and confidence limits, the same digits with `--seed`.

## Context

See ADR-0233: this library may reference `Snip.Miller.Verbs.Stats` for `Stats1Statistic`. Upstream: `pkg/transformers/bootstrap_ci.go`. The draws' order (by field, statistic, resample and group) decides every digit, so follow the source, and take them from the run's one random source.

Measured on `x=1` to `x=5`: `--seed 1 bootstrap-ci -f x` gives `x_mean=3,x_mean_lo=1.8,x_mean_hi=4.2`. `-a nosuch` gives `mlr bootstrap-ci: accumulator "nosuch" not found`, exit 1.

## Acceptance criteria

- [ ] `--help`, each option, an unknown option, a missing value, `-n 0`, `-c 0` and `-c 1` match mlr 6.24.0 in `MillerBootstrapCiDifferentialTests`.
- [ ] With `--seed 1`, `-a mean,median,p10,var -f x,y -g shape -n 200 -c 0.9`, with and without `-i`, matches mlr byte for byte.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.BootstrapCi.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-23: Deferred -> Backlog. BL-425 (Normal) cannot finish mlr -L without it, so it is raised from Low to Normal.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7509c49e 5514173b 2a97230a.

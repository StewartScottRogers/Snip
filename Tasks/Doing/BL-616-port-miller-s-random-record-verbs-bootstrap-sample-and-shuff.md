---
id: BL-616
title: Port Miller's random record verbs: bootstrap, sample and shuffle
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-423]
touches: [Original/Miller/Snip.Miller.Verbs.Sampling.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Sampling.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSamplingVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-616 — Port Miller's random record verbs: bootstrap, sample and shuffle

## Goal

With `--seed`, `bootstrap`, `sample` and `shuffle` choose the same records as mlr 6.24.0.

## Context

See ADR-0233. Upstream: `pkg/transformers/{bootstrap,sample,shuffle}.go`. BL-423 ports Go's generator; until it lands no output can match, which is why this waits for it. Every draw must be the draw mlr makes (`Int63`, `Float64`), in the same order, from the one source the DSL's `urand` shares: `--seed 1 shuffle then put '$y=urand()'` is the test of that.

Measured on `x=1` to `x=5` with `--seed 1`: `bootstrap` gives 1,2,2,2,3; `sample -k 2` gives 1,5; `shuffle then put '$y=urand()'` gives 1,5,3,2,4 with `y=0.6868230728671094` first. `sample -k x` gives `mlr sample: could not scan flag "x" argument "x" as int`, exit 1.

## Acceptance criteria

- [ ] For each of the three verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerSamplingVerbsDifferentialTests`.
- [ ] The measured outputs in Context match, and so do `--seed 1` runs over 1,000 records and `sample -g`.
- [ ] Without `--seed`, a unit test shows `shuffle` emits each input record once and `sample -k` at most k per group.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Sampling.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 39416a3b a60502a8 7a74443b 6af58608.

---
id: BL-616
title: Port Miller's random record verbs: bootstrap, sample and shuffle
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-423]
touches: [Original/Miller/Snip.Miller.Verbs.Sampling.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Sampling.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSamplingVerbsDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/VerbStoppedException.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/VerbStoppedExceptionTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerStopException.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/FamilyVerbAdapter.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/FamilyVerbAdapterTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-616 — Port Miller's random record verbs: bootstrap, sample and shuffle

## Goal

With `--seed`, `bootstrap`, `sample` and `shuffle` choose the same records as mlr 6.24.0.

## Context

See ADR-0233. Upstream: `pkg/transformers/{bootstrap,sample,shuffle}.go`. BL-423 ports Go's generator; until it lands no output can match, which is why this waits for it. Every draw must be the draw mlr makes (`Int63`, `Float64`), in the same order, from the one source the DSL's `urand` shares: `--seed 1 shuffle then put '$y=urand()'` is the test of that.

Measured on `x=1` to `x=5` with `--seed 1`: `bootstrap` gives 1,2,2,2,3; `sample -k 2` gives 1,5; `shuffle then put '$y=urand()'` gives 1,5,3,2,4 with `y=0.6868230728671094` first. `sample -k x` gives `mlr sample: could not scan flag "x" argument "x" as int`, exit 1.

## Acceptance criteria

- [x] For each of the three verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerSamplingVerbsDifferentialTests`.
- [x] The measured outputs in Context match, and so do `--seed 1` runs over 1,000 records and `sample -g`.
- [x] Without `--seed`, a unit test shows `shuffle` emits each input record once and `sample -k` at most k per group.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Sampling.UnitLibrary passes every gate.

## Notes

- `touches` widened: mlr panics, exit 2, when `bootstrap -n 2` has no records, `sample -k` is above 2**45, or `sample -k 0` meets a record whose `NR` is 0. `VerbStoppedException` could only exit 1, so it and `MillerStopException` got an `ExitCode` (1 unless set). `MillerComparer.AssertPanicsAlikeAsync` compares such a run without Go's goroutine trace (ADR-0124). No task in Doing named these files.
- `sample` draws below the record's `NR`, as mlr does, not below its number in its group. Its reservoir grows as records come, where mlr allocates `-k` places at once; so a very large `-k` that mlr has no memory for works in snip.
- A verb that draws before `sample` in the chain changes which records it keeps, because `MillerChain` alternates the draws. Two `put`s already did so. Filed as BL-657, with a line in `KnownDifferences.txt`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 39416a3b a60502a8 7a74443b 6af58608.
- 2026-12-23: Doing -> Done. bootstrap, sample and shuffle choose mlr 6.24.0's records with --seed; 61 differential cases match.

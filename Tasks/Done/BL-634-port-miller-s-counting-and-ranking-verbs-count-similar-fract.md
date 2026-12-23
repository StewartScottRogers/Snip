---
id: BL-634
title: Port Miller's counting and ranking verbs: count-similar, fraction, rank, most-frequent, least-frequent and surv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Tallies.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Tallies.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTalliesVerbsDifferentialTests.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/VerbStoppedException.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests/VerbStoppedExceptionTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerStopException.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/FamilyVerbAdapter.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/FamilyVerbAdapterTests.cs, THIRD-PARTY-NOTICES.txt, Hosts/Snip/Snip.Console.UnitTests/ThirdPartyNoticesTests.cs, Documentation/Product/Upstreams/Miller.md, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0262-miller-verbs-sort-through-the-dsls-sort-and-exit-2-where-mlr-panics-on-a-record.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-634 — Port Miller's counting and ranking verbs: count-similar, fraction, rank, most-frequent, least-frequent and surv

## Goal

The six verbs that count, rank or total records by group answer as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/transformers/{count_similar,fraction,rank,most_frequent,surv}.go`. Take arithmetic and comparison from the DSL built-ins (`+`, `*`, `/`, `<`) through `VerbSurroundings`, so integers stay integers as in mlr.

- `fraction -f b` leaves an empty value's fraction empty; `-p` and `-c` change the output name (`_percent`, `_cumulative_fraction`).
- `rank` is 1,2,2,4; `--sorted` streams and compares neighbours only.
- `surv` with a value that is not a number writes `mlr: couldn't parse "" as number.` with no newline at the end, exit 1.
- `most-frequent` and `least-frequent` sort with Go's sort: measure the order of equal counts beyond twelve groups (BL-274 is about the same sort in `sort`).

## Acceptance criteria

- [x] For each of the six verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerTalliesVerbsDifferentialTests`.
- [x] `most-frequent` and `least-frequent` match mlr on 30 distinct values with equal counts.
- [x] `rank` matches mlr with ties, groups, text values and `--sorted`.
- [x] `surv` matches mlr on a table with censored rows and on the bad value in Context.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Tallies.UnitLibrary passes every gate.

## Notes

- `touches` widened: mlr panics on a record (exit 2) in `fraction` and `rank`, and `VerbStoppedException` could only exit 1, so it and the three
  files that pass it on got an exit code. `surv` is translated from statmodel (BSD-3-Clause), whose notice Snip must carry. No other task in Doing
  names these files.
- Go's sort was already ported (ADR-0103); the verbs reach it through the DSL's `sort`, so nothing was ported twice (ADR-0262).
- A panic's goroutine trace differs on every run, so `-n` with no value and the panics on a record are pinned by unit tests (first line and exit
  code), not by `MillerTalliesVerbsDifferentialTests`.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1a9b1d64 43f4045f 96cd21a5 bd2ff432 82b18e8c.
- 2026-12-23: Doing -> Done. The six verbs match mlr 6.24.0 in 105 differential cases; library at 100% line and branch coverage, worst complexity 10.

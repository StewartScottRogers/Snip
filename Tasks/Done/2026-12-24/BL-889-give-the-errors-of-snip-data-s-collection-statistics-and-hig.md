---
id: BL-889
title: Give the errors of snip data's collection, statistics and higher-order functions mlr's reasons
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-692]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Collections, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/HigherOrder, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Collections, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/HigherOrder, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCollectionErrorReasonDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-889 — Give the errors of snip data's collection, statistics and higher-order functions mlr's reasons

## Goal

With `-x`, an error from a collection, statistics or higher-order function names the reason mlr names.

## Context

BL-692 made `snip data -x` stop at a field that holds an error, as mlr 6.24.0 does, and gave an error value its reason (ADR-0374, `MillerError`). These functions still make `MillerValue.Error`, so snip prints `mlr: field c` where mlr prints `mlr: field c: ` and the reason. Seen in BL-692: `append`, `depth`, `flatten`, `get_keys`, `get_values`, `count`, `antimode` and `distinct_count`. Every other function of the three folders is to be measured too.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- The wordings are in `MillerError`; mlr's are in `pkg/bifs` and `pkg/mlrval/mlrval_new.go` at v6.24.0. Some reasons name another function than the one called (`cbrt` says `atan`), so measure each: one record with a field for each function and operand compares hundreds at once, as `MillerDataErrorDifferentialTests` does.

Closed by BL-928 without building it, by the rule of ADR-0395: only the reason in an error text is missing; the field, the stream and the exit code are mlr's. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares the reason of every function in the Collections, Stats and HigherOrder folders, for each type of operand, with mlr byte for byte.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the reason in an error text is missing; the field, the stream and the exit code are mlr's.

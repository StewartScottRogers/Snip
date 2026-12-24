---
id: BL-890
title: Give the errors of snip data's time, number format, split and join functions mlr's reasons
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-692]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Time, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerTimeErrorReasonDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-890 — Give the errors of snip data's time, number format, split and join functions mlr's reasons

## Goal

With `-x`, an error from a time, number format, split or join function names the reason mlr names.

## Context

BL-692 made `snip data -x` stop at a field that holds an error, as mlr 6.24.0 does, and gave an error value its reason (ADR-0374, `MillerError`). These functions still make `MillerValue.Error`, so snip prints `mlr: field c` where mlr prints `mlr: field c: ` and the reason. Seen in BL-692: `fmtnum`, `datediff`, `dhms2sec`, `dhms2fsec`, `fsec2dhms`, `fsec2hms`, `hms2sec`, `gmt2sec`, `gmt2nsec`, `gmt2localtime` and `strptime`. Every other function of the Time and Conversion folders is to be measured too, except `int`, `float`, `boolean` and `bytes`, which are done.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- The wordings are in `MillerError`; mlr's are in `pkg/bifs` and `pkg/mlrval/mlrval_new.go` at v6.24.0. Some reasons name another function than the one called (`cbrt` says `atan`), so measure each: one record with a field for each function and operand compares hundreds at once, as `MillerDataErrorDifferentialTests` does.

Closed by BL-928 without building it, by the rule of ADR-0395: only the reason in an error text is missing; the field, the stream and the exit code are mlr's. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares the reason of every function in the Time and Conversion folders, for each type of operand, with mlr byte for byte.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the reason in an error text is missing; the field, the stream and the exit code are mlr's.

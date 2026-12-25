---
id: BL-891
title: Give the errors of failed commands, stat and snip data's verbs mlr's reasons
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-692]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/System, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/IMillerSystemRunner.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSystemErrorReasonDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-891 — Give the errors of failed commands, stat and snip data's verbs mlr's reasons

## Goal

With `-x`, the error of a command or `stat` that failed, and one a verb made, names the reason mlr names.

## Context

BL-692 made `snip data -x` stop at a field that holds an error (ADR-0374). Where the reason comes from outside the function, snip prints `mlr: field c` alone. Measured with mlr 6.24.0 on Windows: `exec(3)` gives `exec: "3": executable file not found in %PATH%`; `step -a delta` over text gives `-: unacceptable types string, string with values "y", "x"`; `stats1 -a p50 -i` gives `+: unacceptable types string, error with values "y", (error)`; `json-parse` gives `invalid character 'x' looking for beginning of value`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- A command's exit code and the texts of a missing program differ between Windows and Linux: measure both. `IMillerSystemRunner` and `IMillerFileStatusReader` answer null for every failure, so they need a way to give the text. The verbs make their errors in `MillerArithmetic` and beside it: find them with a search for `MillerValue.Error` in the verb libraries, and add the libraries to `touches`.

Closed by BL-928 without building it, by the rule of ADR-0395: only the reason in an error text is missing; the field, the stream and the exit code are mlr's. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test compares, with mlr byte for byte, the reason of a failed `system`, `exec` and `stat`, and of `step`, `stats1 -i` and `json-parse` over text.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the reason in an error text is missing; the field, the stream and the exit code are mlr's.

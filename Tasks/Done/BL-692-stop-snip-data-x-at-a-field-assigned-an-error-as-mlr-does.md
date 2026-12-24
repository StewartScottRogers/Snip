---
id: BL-692
title: Stop snip data -x at a field assigned an error, as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-660]
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary, Original/Miller/Snip.Miller.Records.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests/MillerDataErrorTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerDataErrorDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerInPlaceDifferentialTests.cs, Documentation/Product/Upstreams/Miller.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-692 — Stop snip data -x at a field assigned an error, as mlr does

## Goal

`snip data -x put '$c=system("x")'` stops with mlr 6.24.0's data error when a field is assigned an error.

## Context

Found in BL-678. snip accepts the main flag `-x` (and `MLR_FAIL_ON_DATA_ERROR`) and does not act on it here: it writes `(error)` and exits 0. mlr, measured with `--icsv --ojson --no-shell -x put '$c=system("x")' in.csv`, prints no records, then `mlr: data error at NR=1 FNR=1 FILENAME=in.csv`, `mlr: field c: system: disabled by --no-shell / MLR_NO_SHELL`, `mlr: exiting due to data error`, exit 1. So an error value must carry its reason. Until it works, `-x` could go in `MillerUnportedOptions`.

## Acceptance criteria

- [x] A differential test compares `-x` with an error from `system` under `--no-shell`, and from at least two other functions, with mlr byte for byte.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- Measured in BL-426, a second case: `mlr --icsv --ojson -x put '$c=abs("x")' in.csv` prints no records, then `mlr: data error at NR=1 FNR=1 FILENAME=in.csv`, `mlr: field c: abs: unacceptable type string with value "x"`, `mlr: exiting due to data error`, exit 1; `MLR_FAIL_ON_DATA_ERROR=1` without `-x` does the same. snip prints `(error)`, exit 0. Such errors come from the functions in `Snip.Miller.Dsl.Functions.UnitLibrary/Math` too, which `touches` does not name yet.
- `touches` was widened: an error value lives in `Snip.Miller.Records`, each function family words its own reason, and the check is in the writer, not in `MillerDslSeams.cs`. The files other lanes held (`MillerDiskFiles.cs`, `MillerProcesses.cs`, `WindowsCommandStart.cs`, `JsonValueWriter.cs`, `TemplateVerb.cs`) were not changed.
- ADR-0374 has the design and what was measured. Reasons still missing are filed: strings and hashes (BL-888), collections and statistics (BL-889), times and number formats (BL-890), failed commands and verbs (BL-891). `tee`, `split` and redirects: BL-892.

## Log

- 2026-12-23: Created.
- 2026-12-23: BL-426 added a measured case.
- 2026-12-24: Backlog -> Doing. Criteria at claim: c0174a37 a5ce72dc.
- 2026-12-24: Doing -> Done. snip data -x and MLR_FAIL_ON_DATA_ERROR stop at a field that holds an error, with mlr's place, reason and exit code; the functions without a reason yet are in BL-888 to BL-891.

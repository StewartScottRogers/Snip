---
id: BL-250
title: Print fmtnum's unhandled-format message to stdout as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerFunctionContext.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/NumberFormatFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/MillerFunctionContextTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion/NumberFormatFunctionsTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerNumberFormat.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion/ConversionCalls.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOutput.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/UnhandledNumberFormatDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0107-miller-fmtnum-ports-gos-fmt-verbs-by-hand.md]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-250 — Print fmtnum's unhandled-format message to stdout as mlr does

## Goal

fmtnum and fmtifnum with a format that has no % or more than one print mlr's 'mlr: unhandled format string ...' line to stdout, as mlr 6.24.0 does, besides giving (error) (fmtnum) or the input (fmtifnum).

## Context

Found by BL-192 (ADR-0107). mlr's GetFormatter does fmt.Printf("mlr: %v\\n", err) on a bad format: fmtnum(17,"abc") prints 'mlr: unhandled format string "abc": no leading "%"' and then (error); fmtnum(17,"%d%d") prints '... needs no "%" after the first'. Miller caches formatters, so measure whether a second call with the same bad format prints again. MillerFunctionContext needs a standard-output seam the evaluator supplies.

## Acceptance criteria

- [x] MillerFunctionContext carries a writer for the program's standard output, and fmtnum and fmtifnum write mlr's measured message to it for a format with no % or more than one, as often as mlr 6.24.0 does.
- [x] Unit tests pin the measured text; dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the library.

## Notes

- Measured on mlr 6.24.0: the line comes again on every call with the same format, once per number of an array or map, for a boolean too, and never for a string, an absent operand or an empty format. It goes out at once, ahead of the batch's records and `print` text, and stays when a later assertion fails.
- The host has to supply the writer, so `touches` gained the wiring in Snip.Miller.UnitLibrary, the format's own file, their tests, a differential test and ADR-0107, which said the line was still to do.
- mlr prints the same line for `--ofmt` and `format-values` and then exits 1; snip answers `not yet ported` for both.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: ddb56767 d50418b6.
- 2026-12-22: Doing -> Done. fmtnum and fmtifnum print mlr's unhandled format line to stdout, once per number and call

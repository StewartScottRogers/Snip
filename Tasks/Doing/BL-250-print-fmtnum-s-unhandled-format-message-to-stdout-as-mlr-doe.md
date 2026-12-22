---
id: BL-250
title: Print fmtnum's unhandled-format message to stdout as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/MillerFunctionContext.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/NumberFormatFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/MillerFunctionContextTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion/NumberFormatFunctionsTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-250 — Print fmtnum's unhandled-format message to stdout as mlr does

## Goal

fmtnum and fmtifnum with a format that has no % or more than one print mlr's 'mlr: unhandled format string ...' line to stdout, as mlr 6.24.0 does, besides giving (error) (fmtnum) or the input (fmtifnum).

## Context

Found by BL-192 (ADR-0107). mlr's GetFormatter does fmt.Printf("mlr: %v\\n", err) on a bad format: fmtnum(17,"abc") prints 'mlr: unhandled format string "abc": no leading "%"' and then (error); fmtnum(17,"%d%d") prints '... needs no "%" after the first'. Miller caches formatters, so measure whether a second call with the same bad format prints again. MillerFunctionContext needs a standard-output seam the evaluator supplies.

## Acceptance criteria

- [ ] MillerFunctionContext carries a writer for the program's standard output, and fmtnum and fmtifnum write mlr's measured message to it for a format with no % or more than one, as often as mlr 6.24.0 does.
- [ ] Unit tests pin the measured text; dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the library.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: ddb56767 d50418b6.

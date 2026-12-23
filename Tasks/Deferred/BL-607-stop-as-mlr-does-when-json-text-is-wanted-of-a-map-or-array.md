---
id: BL-607
title: Stop as mlr does when JSON text is wanted of a map or array that holds a funct
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/MillerValueText.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslFunctionLiteralMeasuredTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-607 — Stop as mlr does when JSON text is wanted of a map or array that holds a funct

## Goal

A built-in function that needs the text of a map or an array holding a funct, and a JSON record writer given a record that holds a funct, stop as mlr 6.24.0 does.

## Context

BL-412 made `print` and `dump` stop this way (`DslValueText`); these two paths write the text elsewhere. Measured with mlr 6.24.0 (`f = func(a) { return a }`): `string([f])`, `strlen([f])`, `contains([f], "a")`, `format("{}", [f])`, `leftpad([f], 30, "x")`, `clean_whitespace([f])` and `splitax([f], ",")` stop with `mlr: internal coding error detected`, exit 1; snip gives `(error)` or text holding the function's name. `mlr --ojson put 'f = func(a) { return a }; $y = f'` and `$y = {"a": f}` write `mlr: internal coding error detected` and `mlr: exiting due to data error` on standard error and `[` on standard output, exit 1; `--ojsonl` does the same without the `[`. DKVP and CSV output write the function's name. Decisions: ADR-0150. Miller is BSD-2-Clause.

## Acceptance criteria

- [ ] Each function call and each JSON and JSON Lines output listed in Context gives mlr 6.24.0's output, message and exit code, pinned by measured tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.

---
id: BL-412
title: Give Miller's built-in functions mlr's answers for funct arguments
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-314]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslFunctValueArguments.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslFunctionLiteralMeasuredTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslCompiler.Calls.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslValueText.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0150-miller-dsl-evaluator-compiles-to-delegates-and-ports-put-and-filter-in-parts.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-412 — Give Miller's built-in functions mlr's answers for funct arguments

## Goal

Built-in functions outside the typing class give mlr 6.24.0's answers when an argument is a funct value (strlen(f), f + 1, f . "x", f == f, -f, min/max/abs, string(f), toupper(f), json_encode(f) and the rest), instead of treating it as absent.

## Context

BL-314 made funct values (ADR-0150): DslFunctValueArguments hands a funct to a built-in as a callback with absent in its place, except to the typing class, which gets the funct itself. Measured with mlr 6.24.0 (f = func(a) { return a }): strlen(f), f + 1, f . "x", f == f, f < 1, -f, !f, f .+ 1, min(f, 1), max(f, 1), abs(f), int(f), boolean(f), depth(f), fmtnum(f, "%d") give (error); string(f), hexfmt(f), toupper(f), sec2gmt(f) give function-literal-000001; length(f) gives 1; json_encode(f) and format_values(f) stop with "mlr: function name not found: json_encode"; {"a": f}, [f] and concat(f, 1) stop with "mlr: internal coding error detected". Snip.Miller.Dsl.Functions' disposition tables (BinaryDispositionTable, UnaryDispositionTable, ComparisonFunctions, MillerCollation) have no funct column, so passing the funct itself needs one. Miller is BSD-2-Clause: pkg/bifs and pkg/mlrval at v6.24.0. Measure every answer with the pinned binary.

## Acceptance criteria

- [x] Each built-in listed in Context gives mlr 6.24.0s output, message and exit code for a funct argument, pinned by measured rows in DslFunctionLiteralMeasuredTests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary,Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

- Touches widened (no task in Doing named these files): `DslCompiler.Calls.cs` chose which functions kept a funct, `DslValueText.cs` writes the text `print` and `dump` stop on, and the Evaluator's `CLAUDE.md` and ADR-0150 said a funct is absent to most functions.
- Measured in one batch: every built-in but the system and clock ones, each argument position a funct, beside each of 12 kinds of value: 3809 calls. snip differed on 1521 before and on none after.
- `json_encode` and `format_values` are not mlr 6.24.0 functions; snip already gave mlr's `function name not found`.
- The same measurement showed three neighbouring faults, fixed here: a first JSON null argument is given back by `madd`, `msub`, `mmul`, `mexp`, `logifit`, `urandint`, `urandrange`, `splita`, `splitax`, `=~` and `!=~`; `median`, `percentile` and `sort_collection` crashed on an array holding bytes or a funct; and printing a map or an array that holds an absent stops as mlr does.
- `depth([f])` gives `(error)` where mlr stops, as ADR-0102 decided for other such values. BL-593 holds what is left: text of a collection holding a funct in string functions, and JSON record output.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 4de8f5bd 785613d6.
- 2026-12-22: Doing -> Done. Built-in functions give mlr 6.24.0 answers for funct arguments; nested functs in string functions and JSON record output are BL-593

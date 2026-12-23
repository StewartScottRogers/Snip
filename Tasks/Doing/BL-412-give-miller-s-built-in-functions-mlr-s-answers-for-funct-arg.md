---
id: BL-412
title: Give Miller's built-in functions mlr's answers for funct arguments
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-314]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslFunctValueArguments.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslFunctionLiteralMeasuredTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-412 — Give Miller's built-in functions mlr's answers for funct arguments

## Goal

Built-in functions outside the typing class give mlr 6.24.0's answers when an argument is a funct value (strlen(f), f + 1, f . "x", f == f, -f, min/max/abs, string(f), toupper(f), json_encode(f) and the rest), instead of treating it as absent.

## Context

BL-314 made funct values (ADR-0150): DslFunctValueArguments hands a funct to a built-in as a callback with absent in its place, except to the typing class, which gets the funct itself. Measured with mlr 6.24.0 (f = func(a) { return a }): strlen(f), f + 1, f . "x", f == f, f < 1, -f, !f, f .+ 1, min(f, 1), max(f, 1), abs(f), int(f), boolean(f), depth(f), fmtnum(f, "%d") give (error); string(f), hexfmt(f), toupper(f), sec2gmt(f) give function-literal-000001; length(f) gives 1; json_encode(f) and format_values(f) stop with "mlr: function name not found: json_encode"; {"a": f}, [f] and concat(f, 1) stop with "mlr: internal coding error detected". Snip.Miller.Dsl.Functions' disposition tables (BinaryDispositionTable, UnaryDispositionTable, ComparisonFunctions, MillerCollation) have no funct column, so passing the funct itself needs one. Miller is BSD-2-Clause: pkg/bifs and pkg/mlrval at v6.24.0. Measure every answer with the pinned binary.

## Acceptance criteria

- [ ] Each built-in listed in Context gives mlr 6.24.0s output, message and exit code for a funct argument, pinned by measured rows in DslFunctionLiteralMeasuredTests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary,Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 4de8f5bd 785613d6.

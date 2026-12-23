---
id: BL-570
title: Give an error for a function value used as a Miller operand
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslFunctValueArguments.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslFunctionLiteralMeasuredTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Arithmetic]
requirement: none
created: 2026-12-22
completed:
---
# BL-570 — Give an error for a function value used as a Miller operand

## Goal

A function value used where a Miller operator or function wants a plain value gives the error the pinned mlr 6.24.0 gives.

## Context

Found in BL-275. With `f=func(a){return a}`, mlr 6.24.0 gives `(error)` for `f+1`, `max(f,2)`, `-f` and `abs(f)`; snip gives 1, 2, absent and absent, because `Runtime/DslFunctValueArguments.cs` in the evaluator puts absent in the argument slot of a function value. The disposition tables in `Arithmetic/BinaryDispositionTable.cs` leave the funct kind out, so passing the function value through also needs a funct row and column there.

## Acceptance criteria

- [ ] Unit tests pin the answers measured on mlr 6.24.0 for a function value on each side of every arithmetic operator and in every one-argument math function.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6aaecee6 45a3a303.

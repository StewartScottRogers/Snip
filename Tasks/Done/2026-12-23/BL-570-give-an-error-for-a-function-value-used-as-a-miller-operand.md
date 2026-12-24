---
id: BL-570
title: Give an error for a function value used as a Miller operand
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Runtime/DslMapEntryAssignable.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslCompiler.Calls.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation/DslCompiler.Expressions.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslFunctionLiteralMeasuredTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Boolean, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Boolean, Documentation/Planning/Decisions/ADR-0100-miller-boolean-functions-take-evaluated-operands-and-return-regex-captures.md, Tasks/Deferred/BL-607-stop-as-mlr-does-when-json-text-is-wanted-of-a-map-or-array.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-570 — Give an error for a function value used as a Miller operand

## Goal

A function value used where a Miller operator or function wants a plain value gives the error the pinned mlr 6.24.0 gives.

## Context

Found in BL-275. With `f=func(a){return a}`, mlr 6.24.0 gives `(error)` for `f+1`, `max(f,2)`, `-f` and `abs(f)`; snip gives 1, 2, absent and absent, because `Runtime/DslFunctValueArguments.cs` in the evaluator puts absent in the argument slot of a function value. The disposition tables in `Arithmetic/BinaryDispositionTable.cs` leave the funct kind out, so passing the function value through also needs a funct row and column there.

## Acceptance criteria

- [x] Unit tests pin the answers measured on mlr 6.24.0 for a function value on each side of every arithmetic operator and in every one-argument math function.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- The answers in Context were already right when this task was claimed: BL-412 (commit 2724e950) passes a funct through and gave the tables their funct row and column. `FunctOperandTests` there pins the first criterion: every arithmetic operator with a funct on each side beside 12 kinds of value, and every one-argument math function given a funct. So Arithmetic, Math and DslFunctValueArguments.cs needed no change.
- Compared with mlr 6.24.0 as whole programs: 5624 lines of binary operators, `min`, `max`, `pow`, `atan2` and `roundm` with a funct (literal in a local, named function, `@o`) on the left, the right or both sides: none differed. Then 6075 programs run one by one, comparing standard output, standard error and exit code: unary operators, functions called with one argument, assignments, output statements, emits, returns, type gates, the higher-order functions and argument counts. 73 differed.
- Fixed from those: `==` and `!=` of two arrays stop with mlr's line when a pair of elements gives an error (snip gave false or true, a choice ADR-0100 recorded); `ENV[f]` reads the variable named `f` whatever the local or function `f` holds; `unset $[m]` and `unset @[m]` with a map or an array ended in an unhandled exception, and with an absent removed the wrong name.
- Not fixed: the programs that still differ need the text of a map or an array that holds a funct or an absent, where mlr stops. That is BL-607, whose Context now lists the forms found here.
- `touches` changed to the files the fixes are in; no task in Doing named them.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6aaecee6 45a3a303.
- 2026-12-23: Doing -> Done. Function-value operands match mlr 6.24.0 but for text of a collection holding one (BL-607); array ==, ENV[name] and unset fixed

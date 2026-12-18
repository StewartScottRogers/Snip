---
id: BL-314
title: Port Miller's DSL function literals and funct values
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-310]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValue.cs, Original/Miller/Snip.Miller.Records.UnitLibrary/MillerValueKind.cs, Original/Miller/Snip.Miller.Records.UnitTests/MillerValueTests.cs, Documentation/Planning/Decisions/ADR-0150-miller-dsl-evaluator-compiles-to-delegates-and-ports-put-and-filter-in-parts.md]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-314 — Port Miller's DSL function literals and funct values

## Goal

Function literals (func(a, b) { ... }) are funct values that locals hold and higher-order functions such as apply, select, sort and fold call, as in mlr 6.24.0.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. Go: pkg/dsl/cst/udf.go (UnnamedFunctionDefinition) and the funct type in types.go; Snip.Miller.Dsl.Functions already has the higher-order functions and HigherOrderFunctionException. Today DslCompiler answers UnnamedFunctionDefinition with the not-yet-ported message.

## Acceptance criteria

- [x] A function literal assigned to a funct local and passed to apply, select, reduce, fold, sort and any/every gives mlr's output in unit tests measured with the pinned binary.
- [x] Misusing a funct value (wrong arity, non-funct argument) gives mlr's exact message, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

- Touches widened (no task in Doing touched them): Records gains MillerValueKind.Function (Go's MT_FUNC; typeof funct, prints as its name) so a funct can sit in a local, field or oosvar; ADR-0150 now says BL-311..314 landed the parts it left out (the location suffix line was stale since BL-313) and records the funct design.
- Translated udf.go (UnnamedUDFNode, UDFCallsite.findUDF, EvaluateWithArguments) and hofs.go's getHOFSpace arity check. A literal is named function-literal-NNNNNN before its body compiles, from DslVerbEnvironment.FunctionLiteralNames (shared by a then chain, as Go counts per process); its call pushes a frame, not a frame set, so it sees and changes its caller's locals. A local read falls back to the named function (so -z no longer calls it absent); f(...) tries the named function, then a funct local (mlr: function "NAME" invoked with argument count N; expected M.). Validator now applies both func and subr return rules to a literal inside a subr, as validate.go does.
- Higher-order builtins in Snip.Miller.Dsl.Functions (apply, select, reduce, fold, sort, any, every) already took MillerFunctionCallback; DslFunctValueArguments passes funct arguments as callbacks (funct itself to the typing class, absent elsewhere) and checks arity before any element, as mlr does even for an empty array. sort's comparator failure names the funct.
- Not matched: other builtins see a funct as absent (strlen(f) is absent, mlr (error)); filed as BL-411 with every measured answer.
- 74 measured rows in DslFunctionLiteralMeasuredTests (all mlr 6.24.0) plus the then-chain numbering test; the not-yet-ported row and DslCompiler.NotYetPorted are gone (nothing is left unported).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9a1ecc62 e70768e6 7126d4c3.
- 2026-12-18: Doing -> Done. Function literals and funct values run as in mlr 6.24.0: held in locals, called, and passed to apply, select, reduce, fold, sort, any and every, with mlr's arity and misuse messages (74 measured rows)

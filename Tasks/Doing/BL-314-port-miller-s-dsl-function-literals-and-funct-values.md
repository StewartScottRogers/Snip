---
id: BL-314
title: Port Miller's DSL function literals and funct values
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-310]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-314 — Port Miller's DSL function literals and funct values

## Goal

Function literals (func(a, b) { ... }) are funct values that locals hold and higher-order functions such as apply, select, sort and fold call, as in mlr 6.24.0.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. Go: pkg/dsl/cst/udf.go (UnnamedFunctionDefinition) and the funct type in types.go; Snip.Miller.Dsl.Functions already has the higher-order functions and HigherOrderFunctionException. Today DslCompiler answers UnnamedFunctionDefinition with the not-yet-ported message.

## Acceptance criteria

- [ ] A function literal assigned to a funct local and passed to apply, select, reduce, fold, sort and any/every gives mlr's output in unit tests measured with the pinned binary.
- [ ] Misusing a funct value (wrong arity, non-funct argument) gives mlr's exact message, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9a1ecc62 e70768e6 7126d4c3.

---
id: BL-313
title: Port put and filter's -w, -W and -z flags and the location suffix of DSL condition errors
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-310]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-313 — Port put and filter's -w, -W and -z flags and the location suffix of DSL condition errors

## Goal

put and filter take -w, -W and -z as mlr 6.24.0 does, and a condition that is not boolean ends its message with at DSL expression line L column C.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. -w and -W print warnings found by Go's pkg/dsl/cst/warn.go; -z is strict mode (absent reads fail). The location suffix needs token positions the parser does not keep yet (Snip.Miller.Dsl.Parser). DslConditionErrorMeasuredTests strips the suffix today; when it lands, compare the whole text.

## Acceptance criteria

- [ ] -w, -W and -z each have a unit test whose output and messages were measured with the pinned mlr 6.24.0.
- [ ] DslConditionErrorMeasuredTests compares mlr's whole message, location suffix included.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: e6d77153 59030970 7126d4c3.

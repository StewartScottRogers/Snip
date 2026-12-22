---
id: BL-225
title: Port Miller's post-parse DSL checks into Snip.Miller.Dsl.Parser
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-173]
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslProgramValidator.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/DslProgramValidatorTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-225 — Port Miller's post-parse DSL checks into Snip.Miller.Dsl.Parser

## Goal

A parsed Miller DSL program that mlr 6.24.0 rejects after parsing is rejected by Snip.Miller.Dsl.Parser with mlr's message.

## Context

BL-173 parses a program into Miller's AST (`DslParser`, ADR-0085) but, like Miller's parser, accepts programs that Miller's AST validator then rejects (Miller's `pkg/dsl/cst` validation at v6.24.0, BSD-2-Clause, so the source may be read). Measured with mlr 6.24.0: `return 1` at top level gives `mlr: return statements are only valid within func/subr blocks`; `func f() { return }` gives `mlr: return statements in func blocks must return a value`; `M_PI = 3` gives `mlr: Constant is not valid on the left-hand side of an assignment`; `for (i = 0; i < 3, true; ) {}` gives `mlr: the non-final triple-for continuation statements must be assignments`. Read the validator for the full list (begin/end placement, func and subr placement, break/continue outside loops, fields in begin/end, and the rest) and measure each message. Add `DslProgramValidator`, taking the `DslNode` root and throwing an exception carrying mlr's stderr text.

## Acceptance criteria

- [ ] Every check Miller's AST validator makes at 6.24.0 rejects its programs with the measured message, each pinned by a unit test in DslProgramValidatorTests.
- [ ] Programs mlr runs without a validation error (such as the BL-173 tree fixtures that mlr accepts) pass the validator.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Parser.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: ffbf63d9 b242595e 3952012a.

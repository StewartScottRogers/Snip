---
id: BL-225
title: Port Miller's post-parse DSL checks into Snip.Miller.Dsl.Parser
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-173]
touches: [Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslProgramValidator.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslValidationException.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslValidationRole.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslValidationScope.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/DslProgramKind.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/DslProgramValidatorTests.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/Snip.Miller.Dsl.Parser.UnitTests.csproj, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/Fixtures, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Compilation, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/Verbs/DslVerbBuilder.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslVerbsTests.cs, Documentation/Planning/Decisions/ADR-0085-miller-dsl-parser-builds-millers-own-ast-shape.md]
requirement: none
created: 2026-12-17
completed: 2026-12-21
---
# BL-225 — Port Miller's post-parse DSL checks into Snip.Miller.Dsl.Parser

## Goal

A parsed Miller DSL program that mlr 6.24.0 rejects after parsing is rejected by Snip.Miller.Dsl.Parser with mlr's message.

## Context

BL-173 parses a program into Miller's AST (`DslParser`, ADR-0085) but, like Miller's parser, accepts programs that Miller's AST validator then rejects (Miller's `pkg/dsl/cst` validation at v6.24.0, BSD-2-Clause, so the source may be read). Measured with mlr 6.24.0: `return 1` at top level gives `mlr: return statements are only valid within func/subr blocks`; `func f() { return }` gives `mlr: return statements in func blocks must return a value`; `M_PI = 3` gives `mlr: Constant is not valid on the left-hand side of an assignment`; `for (i = 0; i < 3, true; ) {}` gives `mlr: the non-final triple-for continuation statements must be assignments`. Read the validator for the full list (begin/end placement, func and subr placement, break/continue outside loops, fields in begin/end, and the rest) and measure each message. Add `DslProgramValidator`, taking the `DslNode` root and throwing an exception carrying mlr's stderr text.

## Acceptance criteria

- [x] Every check Miller's AST validator makes at 6.24.0 rejects its programs with the measured message, each pinned by a unit test in DslProgramValidatorTests.
- [x] Programs mlr runs without a validation error (such as the BL-173 tree fixtures that mlr accepts) pass the validator.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Parser.UnitLibrary passes every gate.

## Notes

- The validator already existed, complete, as `Snip.Miller.Dsl.Evaluator.Compilation.DslProgramValidator` (BL-175) and `put` and `filter` already called it. This task moved it into `Snip.Miller.Dsl.Parser` rather than write a second one, with its own `DslValidationException` that `DslVerbBuilder` turns into the verb's failure, and pinned each check there.
- `touches` widened to the evaluator files the validator moved out of, the test project's fixtures and ADR-0085: no other task in Doing touches Original/Miller.
- Measured on mlr 6.24.0 (247 written programs and the 138 tree fixtures): the first broken rule in a depth-first walk is reported, a node before its children; every check on a DSL string comes before any error from building it (`x[1:2] = 3; break` reports `break`), but each `-e` string is checked and built before the next is parsed.
- `the non-final triple-for continuation statements must be assignments` is not in Miller's validator (`validate.go`) but in its CST builder, so it stays in `DslCompiler`, where `DslPutMeasuredTests` pins it.
- `%%%panic%%%` crashes `snip data put`: BL-470.

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: ffbf63d9 b242595e 3952012a.
- 2026-12-21: Doing -> Done. Miller's validate.go checks live in Snip.Miller.Dsl.Parser, each pinned against mlr 6.24.0; snip data put and filter report them

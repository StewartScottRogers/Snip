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
completed: 2026-12-18
---
# BL-313 — Port put and filter's -w, -W and -z flags and the location suffix of DSL condition errors

## Goal

put and filter take -w, -W and -z as mlr 6.24.0 does, and a condition that is not boolean ends its message with at DSL expression line L column C.

## Context

Split from BL-175 for size (ADR-0150). Miller is BSD-2-Clause: translate mlr 6.24.0's pkg/dsl/cst and measure every output with the pinned binary (ADR-0002). Start from Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/CLAUDE.md; measured tests run whole programs through DslRun. -w and -W print warnings found by Go's pkg/dsl/cst/warn.go; -z is strict mode (absent reads fail). The location suffix needs token positions the parser does not keep yet (Snip.Miller.Dsl.Parser). DslConditionErrorMeasuredTests strips the suffix today; when it lands, compare the whole text.

## Acceptance criteria

- [x] -w, -W and -z each have a unit test whose output and messages were measured with the pinned mlr 6.24.0.
- [x] DslConditionErrorMeasuredTests compares mlr's whole message, location suffix included.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Evaluator.UnitLibrary passes every gate.

## Notes

- Parser: every token and node keeps mlr's line and column (lines at `\n`, columns in UTF-8 bytes, measured with é, € and an emoji); nodes with a made-up token (`[]`, `{}`, `$[]`, `block`) sit at line 1 column 1, as mlr reports them even on line 3. 37 position tests in DslPositionTests.
- Evaluator: if/elif, pattern-action, while, do-while and triple-for errors carry the location; DslConditionErrorMeasuredTests now compares the whole text (its Location() stripping is gone; 11 new rows, plus one for -e strings counting lines from 1). No other test relied on the stripping.
- -w/-W translate warn.go (DslLocalVariableWarnings) faithfully, quirks kept: only the last DSL string that reached its checks counts for -W; fatal warnings win over -X and over a later parse/resolve error; a typed func/subr parameter stops with "Internal coding error detected at file warn.go line 216" (exit 1, even with -X). -z: DslState.AbsentRead at each StrictModeCheck read ($x, $*, @x, locals, $[..], $[[..]], $[[[..]]], @[..], ENV[..], map.attr, func return values).
- Decided (no ADR, the Decisions folder is outside touches): where mlr 6.24.0 panics ($[[n]] in a subr an end block calls) snip keeps ADR-0150's empty-record reading, so -z names "$[[n]]" there. A local named like a func (funct values) still reads as absent under -z until BL-314.
- 70 new measured rows in DslWarningsAndStrictModeMeasuredTests (mlr 6.24.0 over DslRun.Input); the three "not yet ported" flag rows retired. Evaluator 730 tests, parser 339; both libraries 100% line and branch, worst CRAP 10.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: e6d77153 59030970 7126d4c3.
- 2026-12-18: Doing -> Done. put and filter take -w, -W and -z, and non-boolean conditions end with mlr's 'at DSL expression line L column C', all measured against mlr 6.24.0

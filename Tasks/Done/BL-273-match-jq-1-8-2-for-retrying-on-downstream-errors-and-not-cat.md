---
id: BL-273
title: Match jq-1.8.2 for ?// retrying on downstream errors and ? not catching target errors in Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-273 — Match jq-1.8.2 for ?// retrying on downstream errors and ? not catching target errors in Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator's `?//` destructuring alternatives and its `.k?` / `.[]?` / `.[a:b]?` forms behave as jq-1.8.2 does, in ordinary and in path mode.

## Context

Found by BL-239 and measured with the pinned jq-1.8.2 binary (`jq -c`):
- `?//` retries the next alternative on an error raised anywhere after the binding, not only in the body: `[1] | (. as [$a] ?// $a | $a) | if . == 1 then error("x") else . end` gives `[1]`, and `[1] | path(. as [$a] ?// $a | .)` gives `[]` (the invalid path error is raised at the end of `path`). The engine (`JqInterpreter.BindAlternatives`) and path mode (`JqPathEvaluator.BindAlternatives`) catch body errors only, so both raise instead.
- jq compiles `.k?`, `.[k]?`, `.[]?` and `.[a:b]?` to INDEX_OPT/EACH_OPT, which drop only the error of the index itself: `"x" | .a.b?` raises `Cannot index string with string ("a")` and `null | .[error("x")]?` raises `x`. The engine's `Optionally` (JqInterpreter.Access.cs) wraps the whole term in a catch, so it yields nothing. Path mode already matches jq here (JqPathEvaluator.Access.cs `Reach`).
jq is MIT (Documentation/Product/Upstreams/Jq.md): src/execute.c (DESTRUCTURE_ALT, INDEX_OPT, EACH_OPT) and src/compile.c at tag jq-1.8.2 may be read. BCL only.

## Acceptance criteria

- [x] The four programs above have unit tests in Snip.Jq.Evaluator.UnitTests whose expected output was measured from jq-1.8.2, and they pass.
- [x] dotnet build is clean, the fast tests are green and Snip.Jq.Evaluator.UnitLibrary keeps 100% line and branch coverage.

## Notes

- 2026-12-22: `touches` widened from the five named files to the evaluator's `Engine` and `Paths` folders, its
  `CLAUDE.md`, the jq differential tests and the ADR folder: an error raised downstream must travel back through
  every generator between it and the `?//`, so the driver and every node that ran a filter in a C# iterator changed.
  No task in Doing named those files.
- Decision in ADR-0197: `JqGenerator.Recover(error, isDownstream)`, and `JqDriver.RecoverDownstream` for a consumer
  to pass an error to its source.
- Measured beside it and matched: `foreach` and `reduce` take the state (null after an update with no output or a
  recovered error), and `|=` stops its update with a `break` that a `?//` catches.
- 145 programs were compared with the pinned jq-1.8.2 binary on stdout and stderr, with no difference.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b49c948d d25d1be4.
- 2026-12-22: Doing -> Done. ?// alternatives recover from errors raised downstream, and .k?, .[]? and .[a:b]? drop only their own error, as jq-1.8.2 does

---
id: BL-273
title: Match jq-1.8.2 for ?// retrying on downstream errors and ? not catching target errors in Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Access.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Control.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths/JqPathEvaluator.Control.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine/JqInterpreterTests.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths]
requirement: none
created: 2026-12-18
completed:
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

- [ ] The four programs above have unit tests in Snip.Jq.Evaluator.UnitTests whose expected output was measured from jq-1.8.2, and they pass.
- [ ] dotnet build is clean, the fast tests are green and Snip.Jq.Evaluator.UnitLibrary keeps 100% line and branch coverage.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b49c948d d25d1be4.

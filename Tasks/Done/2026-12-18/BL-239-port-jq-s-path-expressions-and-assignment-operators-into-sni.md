---
id: BL-239
title: Port jq's path expressions and assignment operators into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Functions.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqInterpreter.Control.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqGenerators.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine/JqCompilerTests.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-239 — Port jq's path expressions and assignment operators into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator evaluates path(f) and every assignment operator (=, |=, +=, -=, *=, /=, %=, //=) as jq-1.8.2 does, including the 'Invalid path expression' errors.

## Context

Paths mode in the engine (BL-243): a path-tracking evaluation where ., .a, .[n], .[a:b], .[], .., getpath, select-style filters, if, //, reduce/foreach and first/last-style calls yield paths, and anything else raises `Invalid path expression with result X`. Assignment follows builtin.jq's _modify/_assign definitions; it needs setpath/delpaths primitives, which the evaluator keeps internal (the user-facing setpath/delpaths builtins are BL-218 in Snip.Jq.Builtins.Paths, which may reuse them). Code in Paths, tests in Paths; if the engine needs a hook for path mode, keep it to Engine files BL-243 created and note it. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source (src/execute.c, src/compile.c, src/builtin.c) and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081. Split from BL-214 (too big for one run).

## Acceptance criteria

- [x] path(f) and each assignment operator have unit tests whose expected output was measured from jq-1.8.2, including `Invalid path expression` errors and |= empty deleting.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Path mode is `Paths/JqPathEvaluator`: each output a `JqTrackedValue` (value, path, value at path), checked with jq's `jv_identical` (`JqValueIdentity`: same instance, or two computed numbers with the same bits). Modelled on execute.c (PATH_BEGIN/END, INDEX, EACH, SUBEXP, fork points), compile.c (gen_reduce, gen_foreach, gen_and/or, gen_definedor, gen_destructure) and builtin.jq's `_assign`/`_modify`; `JqPathEditing` is jv_getpath/jv_setpath/jv_delpaths (public, for BL-218 to reuse). `path/1` and `getpath/1` are engine intrinsics.
- Engine hooks, added to `touches` during the run (no task in Doing touched them): `JqInterpreter.cs` (the `JqAssignment` entry and the path evaluator field), `JqInterpreter.Functions.cs` (`path`/`getpath` intrinsics; `BindArguments` split out of `Invoke`), `JqInterpreter.Control.cs` (`NewLabelToken`, shared so labels in both modes stay unique), `JqGenerators.cs` (`Catching`/`UntilBreak` made generic), `Engine/JqCompilerTests.cs` (the not-yet-ported test now uses a `JqStringText` node, as assignment is ported) and the project `CLAUDE.md`.
- Not matched, filed as BL-273: `?//` retrying on errors raised after the binding (jq gives `[]` for `[1] | path(. as [$a] ?// $a | .)`; snip raises). Not done: jq's MAX_PATH_DEPTH (10000) `Path too deep` errors. Assignment copies the array or object at each set, so `.[] |= f` is quadratic in the array's length (jq mutates in place).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f3afe5c1 afa6a2f6.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f3afe5c1 afa6a2f6.
- 2026-12-18: Doing -> Done. Snip.Jq.Evaluator evaluates path(f), getpath and every assignment operator as jq-1.8.2 does, including Invalid path expression errors and |= empty deletion

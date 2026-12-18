---
id: BL-300
title: Keep jq's evaluator stack flat for recursive generators and tail calls, as jq-1.8.2 runs a million steps
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-242]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Prelude, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths, Original/Jq/Snip.Jq.Evaluator.UnitTests/Prelude, Documentation/Planning/Decisions/README.md]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-300 — Keep jq's evaluator stack flat for recursive generators and tail calls, as jq-1.8.2 runs a million steps

## Goal

Snip.Jq.Evaluator runs `repeat`, `while`, `until`, `range/3`, `recurse` and a jq function that calls itself in tail position for a million steps, as jq-1.8.2 does, without a .NET stack overflow and in time linear in the steps, in value mode and in path mode.

## Context

Found by BL-242. The evaluator (ADR-0116) runs each node as a nested C# generator, so every step of a recursive jq generator adds a level of nested `MoveNext` frames: the depth is bounded by the thread's stack, and each output passes up through every level (quadratic time). A stack overflow cannot be caught: it ends the process, which for `snip-mcp` is the server.

Measured 2026-12-18 on Windows (secondary thread, default stack; `Snip.Jq.Evaluator` at 9d89322 plus BL-242):

| Program (input `null`) | jq-1.8.2 | snip evaluator |
|---|---|---|
| `[limit(N; repeat(1))] \| length` | `1000000` for N=1e6 (1.3 s) | works at 3000 (0.7 s); stack overflow at 10000 |
| `last(range(0; N; 1))` | `999999` for N=1e6 | works at 1000; stack overflow at 3000 |
| `0 \| until(. >= N; . + 1)` | `1000000` for N=1e6 | works at 1000; stack overflow at 3000 |
| `last(0 \| while(. < N; . + 1))` | `999999` for N=1e6 | (same shape as until) |
| `last(0 \| recurse(if . < N then . + 1 else empty end))` | `1000000` for N=1e6 | (same shape as repeat) |
| `def f: if . >= N then . else (. + 1 \| f) end; 0 \| f` | `1000000` for N=1e6 | works at 1000; stack overflow at 3000 |
| `reduce range(N) as $x (0; . + $x)`, `[range(N)] \| length` | fine | fine at 1e6 (range/2 and reduce are iterative) |

jq gets there because its bytecode VM keeps its fork stack on the heap and turns a call in tail position into a jump (src/execute.c TAIL_CALL, src/compile.c's tail-call optimisation; jq is MIT, BL-026, readable at tag jq-1.8.2). The fix belongs in the engine, not in each builtin: a driver that keeps the generators on an explicit heap stack and lets a generator hand its tail over to a sub-generator (delegation) rather than nesting it, or a different evaluation model with the same effect. The builtin.jq definitions in `Prelude/JqPrelude.cs` should stay jq's own text. Path mode (`Paths/JqPathEvaluator`) needs the same, since `path(..)`, `paths` and `recurse` run there. Non-tail recursion deeper than the stack may still be bounded; say where in an ADR.

Until this lands, a host (BL-221) can raise the limit by running the evaluation on a thread with a large stack.

## Acceptance criteria

- [ ] A unit test runs each program in the table above with N = 1000000 on a thread with .NET's default stack size and gets jq-1.8.2's measured output.
- [ ] The same five generators, wrapped in `path(...)` with N = 100000, give jq-1.8.2's measured last path, pinned by a unit test.
- [ ] An ADR under Documentation/Planning/Decisions records the evaluation model and any recursion that is still bounded by the stack.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: ce5246dd 351b1448 97f09522 820b28fd.

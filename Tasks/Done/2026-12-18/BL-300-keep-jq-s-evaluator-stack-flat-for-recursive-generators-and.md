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
completed: 2026-12-18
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

- [x] A unit test runs each program in the table above with N = 1000000 on a thread with .NET's default stack size and gets jq-1.8.2's measured output.
- [x] The same five generators, wrapped in `path(...)` with N = 100000, give jq-1.8.2's measured last path, pinned by a unit test.
- [x] An ADR under Documentation/Planning/Decisions records the evaluation model and any recursion that is still bounded by the stack.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- Model (ADR-0143): `JqGenerator<T>` objects stepped by `JqDriver<T>` on a heap stack (Yield, YieldLast, Push, Tail; `try`/`label` recover errors). A pipe-shaped node (`JqFlatMap`) tails the generator made from its source's last output, which is how tail calls run flat; nothing looks ahead. Value mode and path mode build the same generators; builtin.jq stays jq's text. No bigger-stack thread was added.
- Tests: `Engine/JqDriverTests` (the eight table programs at 1e6, each on a new default-stack thread via `DefaultStackRunner`) and `Paths/JqPathEvaluatorTests.Recursion` (path mode at 1e5, measured with jq-1.8.2): repeat, range/3, until, while, recurse and the tail-recursive function. range/3 yields numbers, which are not paths, so its outputs are piped to `null` (`last(path(range(0; 100000; 1) | null))` is `[]`), and `path(range(0; 3; 1))` pins jq's invalid-path error. until and the function use a 1e5-deep `{a: ...}` value; while, recurse and repeat keep a constant path (jq copies a growing path per output, so a growing one is quadratic in jq too).
- Still bounded: non-tail recursion (`(. - 1 | f) + 1`, `[f]`, a recursive pipe left side) nests one driver per level: about 1,000 levels on a default stack in Release (the old engine managed 700). Filed as BL-302.
- Timing: the million-step programs take about 1 to 4 s each in Release (jq 1 to 3 s); the evaluator's test run went from under 1 s to about 15 s.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: ce5246dd 351b1448 97f09522 820b28fd.
- 2026-12-18: Doing -> Done. jq's generators run on a heap-stack driver with tail calls: repeat, while, until, range/3, recurse and tail self-calls run 1e6 steps (1e5 in path mode) on a default stack; ADR-0143

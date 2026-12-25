---
id: BL-302
title: Run jq's non-tail recursion on the heap stack, as jq-1.8.2 recurses a million levels
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-300]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Paths, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine, Original/Jq/Snip.Jq.Evaluator.UnitTests/Paths, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/CLAUDE.md, Original/Jq/Snip.Jq.UnitLibrary, Original/Jq/Snip.Jq.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqRecursionDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-302 — Run jq's non-tail recursion on the heap stack, as jq-1.8.2 recurses a million levels

## Goal

Snip.Jq.Evaluator runs a jq function that recurses outside tail position (an operand, an array element, the left of a pipe) a million levels deep without a .NET stack overflow, as jq-1.8.2 does.

## Context

BL-300 (ADR-0143) moved jq's generators onto a heap-stack driver (`JqDriver<T>`), so recursive generators and calls in tail position run in constant thread stack. A node that consumes a sub-generator's outputs itself still runs it on a driver of its own, nested on the thread's stack: operator operands and C builtin arguments (`JqCombinationOutputs`), `JqMappedOutputs`, the source of `JqFlatMap` (pipe left, `if` condition, `as` source, value arguments), array/object/string construction, `reduce`, `foreach`, `and`/`or`/`//`, `path(f)`, `last(f)`. Measured 2026-12-18 on a default-stack thread, Release build: `def f: if . == 0 then 0 else (. - 1 | f) + 1 end; N | f` runs at N=1000 and overflows at N=1500; jq-1.8.2 gives `1000000` for N=1000000, and `def f: if . == 0 then [] else [. - 1 | f] end; 100000 | f | length` gives `1`. One way: let those nodes continue on the outer driver (a consumer frame on the same heap stack that receives each output) rather than nest a driver. See ADR-0143, "Still bounded by the thread's stack".

## Acceptance criteria

- [x] A unit test runs `def f: if . == 0 then 0 else (. - 1 | f) + 1 end; 1000000 | f` and `def f: if . == 0 then [] else [. - 1 | f] end; 100000 | f | length` on a thread with .NET's default stack size and gets jq-1.8.2's measured outputs (`1000000` and `1`).
- [x] ADR-0143 (or a new ADR) states which recursion, if any, is still bounded by the thread's stack.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: the stack overflow ends the process, a crash.
- 2026-12-24: `touches` widened: the limit's exit code and message are the command's (`JqRun`, `JqSystem`, `--ai-help`), its large stack's reason
  changed, and the decision is ADR-0412. No other task in Doing names these files.
- 2026-12-24: Plan as delivered: a generator awaits its sources, and one `JqDriverStack` runs every driver on the heap. That converts every kind
  of node at once, since they all consume through the same few generators, so it landed in one step, not node by node.
- 2026-12-24: `..` kept its place with nested iterators, one level per level of the value; fixed on the spot (`JqDepthFirst`).
- 2026-12-24: Filed BL-948 (comparing very deep values overflows the stack) and BL-949 (`.[] |= f` takes time with the square of the length).

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 8349e185 deea5cf4 820b28fd.
- 2026-12-24: Doing -> Done. snip json recurses a million levels outside tail position on a default stack, and endless recursion ends with jq's message at a fixed limit.

---
id: BL-948
title: Refuse to compare jq values nested more than 10000 deep, as jq does, instead of overflowing the stack
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqValueOrder.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqContainsBuiltin.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine/JqValueOrderDepthTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-948 — Refuse to compare jq values nested more than 10000 deep, as jq does, instead of overflowing the stack

## Goal

`snip json` raises jq-1.8.2's own errors when it compares values nested more than 10,000 deep, and never ends in a .NET stack overflow.

## Context

Found in BL-302 (ADR-0412). `JqValueOrder.Compare` and `JqContainsBuiltin.Contains` recurse on the thread's stack as deep as the values
nest. Measured on 2026-12-24: two arrays nested 6,000,000 deep, made with `reduce range(6000000) as $i (0; [.])`, compared with `==`,
end the process with a StackOverflowException on `JqDeepStackRunner`'s 256 MiB stack, which a host of the .NET API cannot catch; at
1,000,000 deep snip answers `true`. jq-1.8.2 raises a jq error, which `try` catches, from depth 10,001 on (depth 10,000
still answers): `Equality check too deep` for `==` and `!=`, `Comparison too deep` for `<`, `sort` and `unique`, `Containment check too deep` for
`contains`. `$a - $b` and `index($b)` compare elements, so they raise `Equality check too deep` from 10,002 on.
`{a: $a} * {a: $b}` works at any depth measured.

## Acceptance criteria

- [ ] A unit test shows `==`, `!=`, `<`, `sort`, `unique` and `contains` answer at depth 10,000 and raise the measured error at 10,001, and `-` and `index` at 10,001 and 10,002.
- [ ] A unit test shows `try ($a == $b) catch .` gives `"Equality check too deep"` for two arrays nested 1,000,000 deep, on a thread with .NET's default stack size.
- [ ] A differential test compares these programs with jq-1.8.2 byte for byte.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: b2d4234c 575a49a4 42df619c 820b28fd.

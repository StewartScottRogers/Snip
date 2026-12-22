---
id: BL-309
title: Match jq's nan sign, literal negation and -0 in Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-217]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Core/JqNanBuiltin.cs, Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs, Original/Jq/Snip.Jq.Evaluator.UnitTests/Core, Original/Jq/Snip.Jq.Evaluator.UnitTests/Engine]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-309 — Match jq's nan sign, literal negation and -0 in Snip.Jq.Evaluator

## Goal

`snip json` gives jq-1.8.2's answers for `copysign(-3; nan)` (3), `-1.10` (prints `-1.10`) and `copysign(5; -0)` (5).

## Context

Found by BL-217 (ADR-0149) while measuring the math builtins against the pinned jq-1.8.2 binaries (same on jq-windows-amd64 and jq-linux-amd64): jq's `nan` is C's `NAN`, a positive not-a-number, where `Core/JqNanBuiltin` returns `double.NaN`, whose sign bit is set; jq's unary minus (`jv_number_negate`) keeps a literal's digits (`-1.10` prints `-1.10`, `-100000000000000000001` prints as written) where `JqArithmetic.Negate` makes a computed double; and the program literal `-0` is +0 in jq (`[-0 | copysign(5; .)]` is `[5]`, `-0 | modf` is `[0,0]`). Measure each on the binary before pinning, and check `0 * -1` still gives -0.

## Acceptance criteria

- [x] Unit tests in Snip.Jq.Evaluator.UnitTests pin jq-1.8.2's measured output for `-1.10`, `-100000000000000000001` and `-0`, and assert that `nan`'s double has its sign bit clear (as C's `NAN`, which `copysign(-3; nan)` = 3 shows).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

- Measured the same on jq-1.8.2 for Windows and Linux: a zero literal negates to an unsigned zero that keeps its digits
  (`-0.00` is `0.00`), a computed zero to `-0`, and `-1e-1000` keeps its sign. `0 * -1` still gives `-0`.
- BL-395's differential command line gives jq's bytes through `snip json`. A `nan` read from JSON text is still negative: BL-442.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 4f839988 820b28fd.
- 2026-12-21: Doing -> Done. jq-1.8.2's nan sign, literal negation and -0 match; fast tests and every quality gate pass.

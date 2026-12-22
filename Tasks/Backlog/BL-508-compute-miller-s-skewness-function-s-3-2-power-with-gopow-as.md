---
id: BL-508
title: Compute Miller's skewness function's 3/2 power with GoPow as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Stats/MomentFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Stats/MomentFunctionsTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-508 — Compute Miller's skewness function's 3/2 power with GoPow as mlr does

## Goal

The DSL's `skewness` function gives mlr 6.24.0's exact bits, as `**` does since BL-468.

## Context

Found in BL-468. `MomentFunctions` computes its denominator with `Math.Pow(x, 1.5)`, the C runtime's pow; mlr uses Go's, which can differ in the last digit: mlr's `0.5 ** 1.5` is 0.3535533905932738 and the correctly rounded value is 0.35355339059327373. `GoPow.Pow` in the same library is the port (ADR-0184). The `stats1` and `merge-fields` verbs already use a port (`GoMath.PowThreeHalves`). Not measured: an array whose skewness shows the difference. Find one with a random sample against the pinned mlr.

## Acceptance criteria

- [ ] MomentFunctionsTests pins mlr's measured skewness for an array where `Math.Pow` gives other digits.
- [ ] `MomentFunctions` no longer calls `Math.Pow`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.

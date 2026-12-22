---
id: BL-468
title: Port Go's math.Pow so Miller's ** operator matches mlr bit for bit
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoLog.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoTrigonometry/GoExp.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Arithmetic, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/PowerOperatorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-468 — Port Go's math.Pow so Miller's ** operator matches mlr bit for bit

## Goal

Miller's `**` operator gives mlr 6.24.0's exact bits for float results on every platform, through a port of Go's math.Pow.

## Context

Found in BL-177. `PowerFunctions` calls `Math.Pow`, the C runtime's pow; Go computes it in Go. Measured on Windows, mlr against snip data:

- `5**70`: 8470329472543005000000000000000000000000000000000 against 8470329472543004000000000000000000000000000000000
- `7**80`: 4.053621559714439e67 against 4.0536215597144385e67 (both print every digit, without an exponent)
- `1.1**10`: 2.593742460100002 against 2.5937424601000023
- `0.1**7`: 0.00000010000000000000007 against 0.00000010000000000000004
- `1.7**33.3`: 47200769.829521686 against 47200769.82952171

BL-247 covers Go's trigonometric, hyperbolic and cbrt functions but not pow. Go is BSD-3-Clause: confirm the licence is recorded (ADR-0003) before reading src/math/pow.go at the Go release mlr was built with, and keep the notice. `GoMath.PowThreeHalves` in Snip.Miller.Verbs.Stats already ports the 3/2 case. BCL only.

## Acceptance criteria

- [x] PowerFunctionsTests pins mlr's measured value for each expression above, and for infinite, NaN, zero and negative operands.
- [x] `Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/PowerOperatorDifferentialTests.cs` compares the command lines above with the pinned mlr 6.24.0 and passes, and the BL-468 line is gone from KnownDifferences.txt.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- `GoPower` ports go1.24.0's `src/math/pow.go` (BSD-3-Clause, ADR-0121) over the existing `GoLog` and `GoExp`. No new ADR: it applies ADR-0121's decision to one more function.
- mlr's assembly log does not normalize a subnormal, so `1e-310**0.3` is 4.1e-93, not the true 1e-93; snip gives the same.
- `touches` widened by GoLog.cs and GoExp.cs: only their doc comments change, which listed callers and accepted arguments. No task in Doing named them.
- Measured: 60,000 random pairs (fractional, negative, whole, huge and subnormal operands) print the same through the pinned mlr and snip data.
- The DSL's skewness still calls `Math.Pow` and differs from mlr: BL-517.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f953102d 50ee9339 afa6a2f6.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: f953102d 50ee9339 afa6a2f6.
- 2026-12-22: Doing -> Done. Miller's ** and pow give mlr 6.24.0's exact digits through a port of Go's math.Pow

---
id: BL-468
title: Port Go's math.Pow so Miller's ** operator matches mlr bit for bit
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoPow.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoExp.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoLog.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoAcosh.cs, Documentation/Planning/Decisions/ADR-0184-miller-s-power-operator-gives-go-s-amd64-bits-on-every-platform.md, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Arithmetic, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Arithmetic, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/PowerOperatorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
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

- 2026-12-22: added Math/GoPow.cs, GoExp.cs, GoLog.cs and GoAcosh.cs and ADR-0184 to touches: the other ports of Go math live in Math, and pow needs its log and exp. No task in Doing touches them.
- mlr 6.24.0 is built with go1.26.10, not the go1.24.0 the earlier ports cite. Its amd64 builds (Windows, Linux) agree on 181,369 samples; its arm64 build differs in the last digit for exponents with a fraction, so snip gives the amd64 bits everywhere (ADR-0184).
- NaN and Inf read from data are strings to **, so it gives (error); the pinned rows use computed ones.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f953102d 50ee9339 afa6a2f6.
- 2026-12-22: Doing -> Done. ** gives mlr 6.24.0's amd64 bits on every platform, through ports of Go's math.Pow, Exp and Log

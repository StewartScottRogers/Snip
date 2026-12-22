---
id: BL-247
title: Port Go's pure-Go trig, hyperbolic and cbrt functions so Miller's math functions match mlr bit for bit
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-195]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoTrigonometry, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/GoTrigonometry, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/LibraryMathFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/BinaryMathFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/LibraryMathFunctionsTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-247 — Port Go's pure-Go trig, hyperbolic and cbrt functions so Miller's math functions match mlr bit for bit

## Goal
Miller's acos, asin, atan, atan2, acosh, asinh, atanh, cbrt, cos, cosh, sin, sinh, tan and tanh give mlr 6.24.0's exact bits on every platform, by porting the pure-Go implementations in go1.24.0's src/math (asin.go, atan.go, atan2.go, acosh.go, asinh.go, atanh.go, cbrt.go, sin.go, tan.go, trig_reduce.go, sinh.go, tanh.go; BSD-3-Clause, keep the Sun notice).

## Context
Found in BL-195 (ADR-0106): those functions call System.Math, which uses the C runtime's libm and differs from Go by one ulp on some inputs (and may differ again between Windows, glibc and macOS). Measured mismatches on Windows, mlr 6.24.0 vs snip: atanh(0.5) 0.5493061443340548 vs ...549; cbrt(-2) -1.2599210498948732 vs -1.259921049894873; tan(1) 1.557407724654902 vs 1.5574077246549023; acos(0.5) 1.0471975511965976 vs ...979. BL-195 already ports erf, erfc, expm1 and log1p the same way (Math/GoErrorFunctions.cs, GoExpm1.cs, GoLog1p.cs) and they match. Put the ports in Math/GoTrigonometry and point LibraryMathFunctions's table (and BinaryMathFunctions's atan2) at them.

## Acceptance criteria

- [ ] LibraryMathFunctionsTests has rows atanh 0.5, cbrt -2, tan 1 and acos 0.5 with the values mlr 6.24.0 gives (above), and they pass.
- [ ] Each ported Go function has unit tests reaching every branch (argument reduction, Payne-Hanek for huge arguments, special cases), with values measured with mlr -n put 'end{print ...}' where the DSL can spell the input.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: db64062c eb4ad662 73618814.

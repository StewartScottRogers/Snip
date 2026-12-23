---
id: BL-516
title: Compute Miller's exp, log, log10 and erfc with Go's Exp and Log so they match mlr bit for bit
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-247]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/LibraryMathFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoErrorFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/NormalDistribution.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/LogisticFitFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoLog.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoTrigonometry/GoExp.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/LibraryMathFunctionsTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/GoMathPortsTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/GoTrigonometry]
requirement: none
created: 2026-12-22
completed:
---
# BL-516 — Compute Miller's exp, log, log10 and erfc with Go's Exp and Log so they match mlr bit for bit

## Goal

Miller's exp, log and log10, and the functions built on them (erfc, qnorm, invqnorm, logifit), give mlr 6.24.0's exact bits on every platform.

## Context

Found in BL-247. These still call `Math.Exp` and `Math.Log` in Snip.Miller.Dsl.Functions, which are the platform's C library. Measured on Windows against mlr 6.24.0 on the same 24,026 arguments, the printed result differed for exp on 1463, log on 341, log10 on 306 and erfc on 308 (sin, cos, tan, the hyperbolic functions and the ports of ADR-0117 and ADR-0121 differed on none). Examples, mlr then snip:

- exp(-0.73970808390388054): 0.4772532130832686, 0.4772532130832687
- log(0.64540008006832572): -0.43788487530428066, -0.4378848753042806
- log10(0.64540008006832572): -0.1901709850535426, -0.19017098505354257
- erfc(1.3198844476925489): 0.06195767909068697, 0.061957679090686966

`GoTrigonometry/GoExp.cs` ports Go's amd64 archExp for arguments that are not negative; it needs archExp's scaling below the normal range for negative ones. `GoMath.Exp` and `GoMath.Log` in Snip.Miller.Verbs.Stats already port both in full (ADR-0138), including the log of a subnormal. Go is BSD-3-Clause (ADR-0121). qnorm and invqnorm (over erfc and `Math.Exp`) and logifit were not part of that measurement.

## Acceptance criteria

- [ ] LibraryMathFunctionsTests pins mlr's measured value for each example above, for exp of an argument whose result is subnormal, and for log(1e-310), and they pass.
- [ ] No `Math.Exp` or `Math.Log` call is left under Math in Snip.Miller.Dsl.Functions.UnitLibrary, except where a comment says why its answer equals mlr's.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: abb9abeb 6ae6d50e 73618814.

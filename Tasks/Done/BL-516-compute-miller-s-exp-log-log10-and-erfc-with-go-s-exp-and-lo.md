---
id: BL-516
title: Compute Miller's exp, log, log10 and erfc with Go's Exp and Log so they match mlr bit for bit
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-247]
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/LibraryMathFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoErrorFunctions.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/NormalDistribution.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/LogisticFitFunction.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoLog.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math/GoTrigonometry/GoExp.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/LibraryMathFunctionsTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/GoMathPortsTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/GoTrigonometry, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math/LogisticFitFunctionTests.cs, Documentation/Planning/Decisions/ADR-0306-miller-exp-log-log10-and-erfc-use-the-dsl-librarys-own-ports-of-gos-amd64-exp-and-log.md, Documentation/Planning/Decisions/ADR-0117-miller-cbrt-and-acosh-use-ports-of-gos-math.md, Documentation/Planning/Decisions/ADR-0121-miller-asin-acos-atan-atan2-and-atanh-use-ports-of-gos-math.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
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

- [x] LibraryMathFunctionsTests pins mlr's measured value for each example above, for exp of an argument whose result is subnormal, and for log(1e-310), and they pass.
- [x] No `Math.Exp` or `Math.Log` call is left under Math in Snip.Miller.Dsl.Functions.UnitLibrary, except where a comment says why its answer equals mlr's.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Dsl.Functions.UnitLibrary passes every gate.

## Notes

- Neither shared GoMath nor ported again: GoExp and GoLog, already in this library, were completed where they are (ADR-0306).
- `touches` widened by LogisticFitFunctionTests.cs, for logifit's measured rows, and by the ADR folder: ADR-0306, its index row, and
  the status lines of ADR-0117 and ADR-0121. No other task in Doing named them.
- Compared as printed text with mlr 6.24.0 on Windows, seeded sample, rows that differed before and after: exp 8,467 of 100,037 and 0;
  log 16,597 of 100,037 and 0; log10 16,156 of 100,037 and 0; erfc 5,658 of 100,037 and 0; qnorm 3,434 of 100,037 and 0;
  invqnorm 5,457 of 100,037 and 0; logifit 5,017 of 101,331 and 0. The same after counts with .NET's hardware intrinsics off.
- The words NaN and Inf in a CSV field gave (error) in both tools, so NaN, the infinities and the zeros were also given as DSL
  expressions (`sqrt(-1)`, `1/0`): 52 of 54 calls agreed. The two that did not are invqnorm of NaN, as before this task: BL-742.
- mlr's exp has another path for a processor without fused multiply-add. It was read in Go's source, not observed: `GODEBUG=cpu.fma=off`
  changed no result. Linux and macOS were not compared with mlr here; the pinned rows run there in CI.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: abb9abeb 6ae6d50e 73618814.
- 2026-12-23: Doing -> Done. exp, log, log10, erfc, qnorm, invqnorm and logifit print what mlr 6.24.0 prints on about 100,000 measured arguments each.

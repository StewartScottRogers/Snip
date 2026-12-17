---
id: BL-262
title: Fix CI failure Call_Arguments_GivesMillersAnswer on macOS (asin, atan)
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Math, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Math, Documentation/Planning/Decisions]
lane: no
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-262 — Fix CI failure Call_Arguments_GivesMillersAnswer on macOS (asin, atan)

## Goal

Miller's `asin` and `atan` (and `acos`, `atan2`, `atanh`, which Go builds the same way) give mlr 6.24.0's bits on Windows, Linux and macOS, so `Call_Arguments_GivesMillersAnswer` passes on macOS.

## Context

CI run 50117766049, job "Build and test (macos-latest)", step "Fast tests": rows `("asin","0.5","float 0.5235987755982989")` and `("atan","-0.5","float -0.4636476090008061")` differ in the last digit. `Math.Asin`/`Math.Atan` call the platform's libm; Go computes them in pure Go (`src/math/asin.go`, `atan.go`, no amd64 assembly), so mlr answers the same everywhere. Same approach as BL-252 (ADR-0117); part of BL-247's wider scope.

## Acceptance criteria

- [x] `asin`, `acos`, `atan`, `atan2` and `atanh` in `Snip.Miller.Dsl.Functions.UnitLibrary` are ports of go1.24.0's `src/math` (no `System.Math` call for them), with the BSD-3-Clause attribution and an ADR.
- [x] `GoMathPortsTests` pins several measured mlr 6.24.0 values per function, reaching every branch, and the library's fast tests pass.

## Notes

- Ported go1.24.0 asin.go, atan.go, atan2.go, atanh.go as GoArcTangent, GoAtan2, GoAtanh (ADR-0121). 400 random mlr 6.24.0 results agree bit for bit for all five functions (Windows BCL differed on 500 of 2,000). Library tests 2671 passed, solution build clean, all fast tests green, Measure-CodeQuality -Library 0 failing members. Still on System.Math: sin, cos, tan, sinh, cosh, tanh, asinh, exp, log, log10 (BL-247).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8e7fbefa 6d53d2ee.
- 2026-12-17: Doing -> Done. Miller's asin, acos, atan, atan2 and atanh use ports of Go's math, so they give mlr's answers on every platform

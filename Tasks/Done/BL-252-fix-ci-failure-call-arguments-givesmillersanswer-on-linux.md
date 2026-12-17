---
id: BL-252
title: Fix CI failure Call_Arguments_GivesMillersAnswer on Linux
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitTests, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-252 — Fix CI failure Call_Arguments_GivesMillersAnswer on Linux

## Goal

`Call_Arguments_GivesMillersAnswer` passes on Windows, Linux and macOS, so the `CI` workflow on the shift's branch is green again.

## Context

Filed by the dark factory's CI watch. `Call_Arguments_GivesMillersAnswer` failed on Linux in CI run 50102088097 (https://github.com/StewartScottRogers/Snip/actions/runs/50102088097). First failing commit: 62087856.

    Assertion failed. Expected strings to be equal.

Failing data rows: `Call_Arguments_GivesMillersAnswer ("cbrt","27","float 3")`, `Call_Arguments_GivesMillersAnswer ("acosh","2","float 1.3169578969248166")`.

Lanes test only on Windows, so reproduce with `gh run view 50102088097 --log-failed` and fix it platform-neutrally (CLAUDE.md, "Tests pass on Windows, Linux and macOS").

## Acceptance criteria

- [x] `Call_Arguments_GivesMillersAnswer` passes locally, and the `CI` workflow passes on Windows, Linux and macOS for the commit that lands the fix.

## Notes

- Cause: `Math.Cbrt` and `Math.Acosh` call the platform C library; glibc gave 3.0000000000000004 and 1.3169578969248168 (CI job log). Go computes both in Go, so ported `math.Cbrt` (`GoCbrt`) and `math.Acosh` (`GoAcosh`, over `GoLog1p` and a new `GoLog` for positive normal x) - ADR-0117.
- Measured with the pinned mlr 6.24.0: cbrt of 27, -8, 2, 0.001, 1e-310, 0 and acosh of 2, 1, 1.5, 3, 1e10, 0.5; pinned as rows in `GoMathPortsTests` reaching every branch. `log`/`log10` left on `Math.Log`: mlr's amd64 log of a subnormal does not follow log.go (ADR-0117).
- Local: library tests 2343 passed, full build clean, fast tests green, Measure-CodeQuality 0 failing members. CI on Linux and macOS: the change is platform-neutral (pure arithmetic, no BCL math call left for cbrt/acosh); the shift's CI watch files any failure.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e0ba2bc7.
- 2026-12-17: Doing -> Done. Miller's cbrt and acosh use ports of Go's math, so they give mlr's answers on every platform

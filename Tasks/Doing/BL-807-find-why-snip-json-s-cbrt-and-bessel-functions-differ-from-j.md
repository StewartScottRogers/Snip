---
id: BL-807
title: Find why snip json's cbrt and Bessel functions differ from jq's on GitHub's Linux runner
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Math.UnitLibrary/Libm, Original/Jq/Snip.Jq.Builtins.Math.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-807 — Find why snip json's cbrt and Bessel functions differ from jq's on GitHub's Linux runner

## Goal

`snip json`'s `cbrt`, `j1`, `y0` and `y1` give the pinned jq's digits on GitHub's Linux runner too, or an ADR says why they cannot.

## Context

Found by BL-804 on run 51508724151 (ubuntu-latest, image ubuntu-26.04 20261214.36.1), where `JqDifferentialTests.MathBuiltins_ValuesThePlatformsAgreeOn_MatchesJq` fails for one row:

`jq -n -c '[1, 2, 3] | map(cbrt), map(expm1), map(log1p), map(j0), map(j1), map(y0), map(y1), (jn(1; 2)), (yn(1; 2))'`

| | jq 1.8.2 | snip |
|---|---|---|
| `3 \| cbrt` | 1.4422495703074083 | 1.4422495703074085 |
| `3 \| j1` | 0.33905895852593637 | 0.3390589585259364 |
| `2 \| y0`, `3 \| y0` | 0.5103756726497451, 0.3768500100127904 | 0.510375672649745, 0.37685001001279034 |
| `3 \| y1` | 0.3246744247917999 | 0.3246744247918 |

The cause is not known. The same build and the same jq agree in a container of Ubuntu 26.04 (glibc 2.43-2ubuntu2.9) and in one with glibc 2.39, both on one Intel processor. jq's Linux binary is statically linked, so it brings its own C library, while snip calls the machine's `libm.so.6` (`LinuxCMath`) and `System.Math`. So the runner's own libm, or the variant it picks for the runner's processor, is the first thing to look at. `GLIBC_TUNABLES=glibc.cpu.hwcaps=-FMA,-AVX2` changed no digit in the container. Runners have different processors, so the row may pass on some runs.

Start by printing the runner's processor, `ldd --version` and both programs' output in a run started by hand. `CLAUDE.md` of the library says never to port a libm algorithm because jq's digits are the platform library's: on Linux they are those of the library built into jq, so that rule is open to change here. Do not drop the row or round the comparison.

## Acceptance criteria

- [ ] The cause is stated under Notes with the processor and libm version of a runner that shows it.
- [ ] The row passes in a run of `integration.yml` on ubuntu-latest, or an ADR says why the digits cannot match.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: aec22b06 0bfa9f39 45a3a303.

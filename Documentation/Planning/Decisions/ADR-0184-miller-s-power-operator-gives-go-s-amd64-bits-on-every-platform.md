# ADR-0184: Miller's ** gives Go's amd64 bits on every platform

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-468)

## Context

Miller's `**` and `pow` called `Math.Pow`, the platform's C library, whose last digits differ from mlr's
on many inputs (`1.1**10`). mlr 6.24.0 is built with go1.26.10, whose `math.Pow` is Go code
(`src/math/pow.go`): whole exponents use only multiplication, and an exponent with a fraction also calls
`Exp` and `Log`, which are assembly on some processors. Go is BSD-3-Clause (ADR-0103, ADR-0106).

Measured on 181,369 bases and exponents (random ones of nine kinds, and special cases): mlr's Windows
amd64 and Linux amd64 builds agree on every one. The Linux arm64 build, run under qemu, differs on about
15,000, all with an exponent that has a fraction: Go's arm64 `Exp` is another algorithm, and its `Log` has
no assembly there. `2.0**0.75` is 1.681792830507429 on amd64 and 1.6817928305074292 on arm64. mlr's two
macOS builds were not run; they are built from the same per-processor sources.

## Decision

- Port `pow.go` (`GoPow`), and Go's amd64 `Exp` (`GoExp`) and `Log` (`GoLog`) for the arguments `Pow`
  passes them. `Exp` follows Go's fused multiply-add path, which Go takes when the processor has it.
- Give the amd64 answer on every platform, as Miller's other ports of Go's math do, so one script gives
  one result everywhere. `KnownDifferences.txt` lists the arm64 difference.

## Consequences

`**` gives the amd64 builds' bits on Windows, Linux and macOS; `PowerOperatorDifferentialTests` compares
random samples. Beside an arm64 mlr, a result with a fractional exponent can differ in the last digit.

# ADR-0117: Miller's cbrt and acosh use ports of Go's math, not the BCL's

- Status: Accepted; what it says of `log` and `log10` is replaced by ADR-0306
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-252)

## Context

`Snip.Miller.Dsl.Functions.UnitLibrary` gave Miller's `cbrt` and `acosh` through `Math.Cbrt` and
`Math.Acosh`, which call the platform's C library. On Windows they matched mlr 6.24.0; on Linux
(glibc) CI measured `cbrt(27)` as 3.0000000000000004 and `acosh(2)` as 1.3169578969248168, where
mlr gives 3 and 1.3169578969248166. Go computes both in Go (`src/math/cbrt.go`, `src/math/acosh.go`,
BSD-3-Clause, from FreeBSD's msun), so mlr's answers are the same on every platform.

## Decision

Port Go 1.24.0's `math.Cbrt` (`GoCbrt`) and `math.Acosh` (`GoAcosh`, over the existing `GoLog1p`
and a new `GoLog`), as `GoLog1p` and `GoExpm1` already are. `GoLog` ports `log.go` only for the
positive normal x that `acosh` passes it (x > 2): measured, mlr's amd64 `log` of a subnormal
(`log(1e-310)` = -709.0850815488945) does not follow `log.go`, so Miller's own `log` and `log10`
stay on `Math.Log` until a task measures and ports that behaviour.

## Consequences

`cbrt` and `acosh` give mlr's bytes on Windows, Linux and macOS, pinned by measured rows that
reach every branch in `GoMathPortsTests`. The other `Math.*` functions in `LibraryMathFunctions`
still depend on the platform's C library.

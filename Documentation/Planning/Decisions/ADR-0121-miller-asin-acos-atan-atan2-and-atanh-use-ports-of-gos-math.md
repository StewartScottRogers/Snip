# ADR-0121: Miller's asin, acos, atan, atan2 and atanh use ports of Go's math, not the BCL's

- Status: Accepted; what it says of `exp`, `log` and `log10` is replaced by ADR-0306
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-263)

## Context

CI on macOS (run 50117766049) failed `Call_Arguments_GivesMillersAnswer` for `asin(0.5)` and
`atan(-0.5)`: `Math.Asin` and `Math.Atan` call the platform's C library, and macOS's libm rounds
the last digit differently from mlr 6.24.0. Go computes `Asin`, `Acos`, `Atan`, `Atan2` and
`Atanh` in pure Go on amd64 (`haveArch*` is false for each in go1.24.0's `src/math/stubs.go`), so
mlr's answers are the same on every platform. ADR-0117 (BL-252) settled the same problem for
`cbrt` and `acosh` by porting Go.

## Decision

Port go1.24.0's `src/math/asin.go` and `atan.go` (`GoArcTangent`: `Asin`, `Acos`, `Atan`, with
Cephes' `xatan`/`satan`), `atan2.go` (`GoAtan2`) and `atanh.go` (`GoAtanh`, over the existing
`GoLog1p`), and point `LibraryMathFunctions` and `BinaryMathFunctions` at them. Go is BSD-3-Clause
(Copyright 2009 The Go Authors); `atanh.go` keeps FreeBSD's Sun notice and `atan.go` credits the
Cephes Math Library (Stephen L. Moshier, "may be used freely"), both in the classes' doc comments.
Go's constant `3*Pi/4` is written out as a literal, since C#'s `3 * Math.PI / 4` rounds twice.

Measured: 400 random arguments run through mlr 6.24.0 and the ports agree bit for bit for all five
functions, where the BCL on Windows differed on 500 of the 2,000 results.

## Consequences

These five give mlr's bytes on Windows, Linux and macOS. Still on `System.Math`, and so still
platform-dependent: `sin`, `cos`, `tan` (Go's pure-Go versions need `trig_reduce.go`'s Payne-Hanek
reduction), `sinh`, `cosh`, `tanh` and `asinh` (pure Go over `Exp`/`Log`, which are amd64 assembly
in mlr's build), and `exp`, `log`, `log10` (amd64 assembly in Go, so a pure-Go port would not
match mlr). BL-247 carries them.

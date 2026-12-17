# ADR-0097: Miller's math functions port Go's math where the BCL differs, and draw from an injected random source

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-195)

## Context

Miller 6.24.0's math class (`pkg/bifs/mathlib.go`, `arithmetic.go`, `random.go`, `pkg/lib/mlrmath.go`)
computes with Go's `math` package, so mlr's answers are Go's bits. The BCL has no `erf` or `erfc`, and
its `double.ExpM1` and `double.LogP1` are `Exp(x) - 1` and `Log(1 + x)`, which lose the digits mlr
keeps near zero (`expm1(1e-10)` is `0.000000000100000000005` in mlr). `System.Math`'s other functions
call the C runtime's libm, which matched mlr on most measured inputs but differs by one ulp on some
(`tan(1)`, `acos(0.5)`, `cbrt(-2)`, `atanh(0.5)` on Windows). The `urand` family draws from Go's
`math/rand` generator, which tests cannot pin unless the draws come through a seam.

## Decision

- The type behaviour is Miller's own disposition vectors and matrices, transcribed into
  `MathDispositions` (one-argument `mudispo`, `atan2`, `min`, `max`); `roundm` uses `**`'s table,
  which is the same matrix.
- `erf`, `erfc`, `expm1` and `log1p` are ported line for line from go1.24.0's `src/math`
  (BSD-3-Clause, the Sun notice kept), and `qnorm`/`invqnorm` from Miller's `mlrmath.go`; all match
  mlr bit for bit on every measured input.
- The other one-argument functions call `System.Math` for now. Porting Go's pure-Go trig,
  hyperbolic and `cbrt` implementations (with `trig_reduce.go`'s Payne-Hanek reduction) is BL-238,
  which carries the measured one-ulp mismatches as its acceptance rows.
- Go's `int64(f)` on amd64 gives the most negative int for NaN and out-of-range floats, where C#
  saturates: `GoConversions.ToInt64` keeps Go's answer (`roundm(7, 0)` is `-9223372036854775808`).
- `MillerFunctionContext.RandomSource` (`IMillerRandomSource`: Go's `Float64`, `Uint32` and `Int63`
  draws) is a settable property that starts as an unseeded `MillerRandomSource`, so other code that
  builds a context is unchanged; the host sets it for `--seed`, and tests set a fixed source. Seeded
  sequences are .NET's, not Go's: matching Go's generator bit for bit is not attempted.
- Miller exits with an internal error if `invqnorm`'s Newton iteration passes 30 steps; snip stops
  there with its estimate. No double in (0, 1) was found to reach it.

## Consequences

Every math function is registered with Miller's arity and measured behaviour. Until BL-238 lands,
the `System.Math`-backed functions may differ from mlr in the last digit on some inputs, and may
differ between Windows, Linux and macOS.

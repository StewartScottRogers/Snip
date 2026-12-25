# ADR-0149: jq's math builtins call the platform C library, as jq does

- Status: Accepted; amended by ADR-0407 (the Bessel functions on x86-64 Linux are managed code)
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-217)

## Context

BL-217 ports jq-1.8.2's math builtins (src/libm.h through builtin.c's `LIBM_DD`, `LIBM_DDD`, `LIBM_DDDD` and
`LIBM_DA` macros, plus builtin.jq's `abs`, `have_decnum` and `have_literal_numbers`) into
`Snip.Jq.Builtins.Math`. jq passes each double straight to the C library it was linked against, so its answers are
that library's, and they differ by platform. Measured on 600 random arguments per function with jq-windows-amd64 and
jq-linux-amd64 (run under WSL), the two binaries disagree in the last digit for most transcendental functions
(`j0` on 380 of 600, `cbrt` on 309, `erf` on 146, even `cos` on 23), and in what exists:

- jq-windows-amd64 has no `exp10`, `gamma`, `significand`, `lgamma_r`, `drem` or `scalb`; each raises
  `Error: NAME/ARITY not found at build time` (the `_NO` macros).
- glibc's `gamma` is `lgamma`; jq's macOS build defines `gamma` as `tgamma` (builtin.c, `#ifdef __APPLE__`).
- `frexp` of an infinity or not a number stores exponent -1 on Windows, 0 on Linux.
- `scalbln` takes a C `long`: 32 bits on Windows, so `scalbln(1; 1e10)` is 0 there and +inf on Linux.

BL-263 (ADR-0121) ported Go's math for Miller because mlr computes in pure Go on every platform. jq is the opposite
case: its oracle is the platform's own libm. A first attempt here translated fdlibm (FreeBSD msun's `s_erf.c`,
`e_lgamma_r.c`, `e_j0.c`, `e_j1.c`, `e_jn.c`, `s_expm1.c`, `s_log1p.c`): it agreed with jq-linux on most arguments
but with jq-windows on few (`j0` 374 of 600 differed), since the Universal C Runtime does not use fdlibm.

## Decision

1. **Call the platform's C library, as jq does.** The functions `System.Math` already takes from the C library
   (`acos` ... `tanh`, `cbrt`, `pow`, `atan2`) use it. The ones the BCL lacks (`erf`, `erfc`, `expm1`, `log1p`,
   `lgamma`, `tgamma`, `j0`, `j1`, `y0`, `y1`, `jn`, `yn`, `exp2`, `exp10`, `hypot`) are called through `DllImport`
   in the C library jq links: `ucrtbase.dll` (Windows), `libm.so.6` (Linux), `libSystem.B.dylib` (macOS;
   `exp10` is `__exp10` there). This is interop from the BCL, not a package; the declarations are blittable, so it is
   ahead-of-time compatible.
2. **Exact functions are managed code.** Where IEEE 754 and C99 fix the bits (`floor`, `ceil`, `trunc`, `round`,
   `rint`, `nearbyint`, `fabs`, `sqrt`, `fma`, `copysign`, `fmod`, `fmin`, `fmax`, `fdim`, `nextafter`,
   `nexttoward`, `ldexp`, `scalbln`, `scalb`, `logb`, `significand`, `frexp`, `modf`) Snip computes them; `remainder`
   and `drem` translate fdlibm's `e_remainder.c` (Sun's licence, notice kept). Where C leaves a choice open (`fmin`
   and `fmax` of equal arguments, `scalb` of a fractional power) they give glibc's measured answer. C's conversion of
   a double to `int` or `long` (`ldexp`, `scalbln`, `jn`, `yn`) is x86-64's `cvttsd2si`: the type's smallest value
   when the double is not a number or does not fit. `lgamma_r`'s sign is computed exactly beside C's `lgamma`.
3. **The platform quirks are a parameter.** `JqMathBuiltins.Register(catalogue, JqMathPlatform)` registers the
   missing-function errors, `gamma`, the `frexp` exponent and the `scalbln` width of the named platform's jq build;
   `Register(catalogue)` picks the running one. Tests pin all three platforms' quirks on any operating system.
4. **`abs`** is builtin.jq's `if . < 0 then - . else . end`: `null` and the booleans sort below 0 and cannot be
   negated, strings, arrays and objects come back as they are, and a negative number read from JSON keeps its digits
   (`-1.10` gives `1.10`). **`have_decnum` and `have_literal_numbers`** are `true`, as both release binaries answer.

## Consequences

On Windows every math builtin gives jq-windows-amd64's bits on all 600 random arguments of the measurement, except
`lgamma`: jq's mingw build takes `lgamma` from mingw-w64's own library, not the Universal C Runtime (262 of 600 differ
in the last digits; `Conformance` keeps it as a known difference). On Linux the answers are the running glibc's:
under glibc 2.43 (WSL) `asinh`, `acosh`, `atanh`, `erf`, `erfc`, `lgamma` and `tgamma` differ from jq-linux-amd64's
statically linked older glibc in the last digit on some arguments, because glibc 2.41 onwards ships correctly rounded
versions; `j0`, `j1`, `y0`, `y1`, `jn`, `yn`, `expm1`, `log1p`, `hypot`, `exp2` and `exp10` agree. macOS was not
measured; it calls libSystem as jq's macOS build does. Unit tests run on every platform pin arguments on which both
measured binaries agree; arguments on which they differ are pinned in Windows-only tests.

Not changed here, found while measuring, and filed as follow-up work for `Snip.Jq.Evaluator`: jq's `nan` is a
positive not-a-number (`copysign(-3; nan)` is 3, Snip's core `nan` is negative), unary minus on a literal keeps its
digits in jq (`-1.10` prints `-1.10`), and jq reads the program literal `-0` as +0 (`copysign(5; -0)` is 5).

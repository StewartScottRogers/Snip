# ADR-0407 — snip json computes the Bessel functions itself on x86-64 Linux, and cbrt stays the machine's

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-807)
- **Amends:** ADR-0149, for `j0`, `j1`, `jn`, `y0`, `y1` and `yn` on x86-64 Linux

## Context

jq-linux-amd64 is static: it carries the C library of the Ubuntu 24.04 it was built on. ADR-0149 calls the machine's `libm.so.6`
instead, which gave jq's digits for all but seven functions. On GitHub's Linux runner `cbrt`, `j1`, `y0` and `y1` differ too.

**Cause.** The runner installs Ubuntu's `amd64v3` packages, compiled for x86-64-v3 processors. There the compiler joins a multiplication
and an addition into one instruction that rounds once (FMA) instead of twice. The plain `cbrt` holds no such instruction and the
`amd64v3` one holds 8 (2,873 against 1,287 in the whole library). `sin` is the same in both on a processor with FMA, because the plain
library picks a fused version of it by the processor; `cbrt` and the Bessel functions have one version only. Another system whose glibc
is compiled for x86-64-v3 can be expected to behave as the runner does; none was measured.

Measured in a container, the pinned jq against libc6 2.43-2ubuntu2.9 in both builds, on 40,000 arguments from 2e-9 to 5e8:

| | `amd64` differs | `amd64v3` differs |
|---|---|---|
| `cbrt` | 0 | 7,775 |
| `j0`, `j1` | 0, 0 | 6,164, 6,074 |
| `y0`, `y1` | 0, 0 | 9,036, 6,483 |
| `jn(3; x)`, `yn(3; x)` | 0, 0 | 9,262, 14,123 |
| `hypot(x; 1.7)` | 0 | 5,211 |
| `exp2`, `exp10` | 0, 0 | 23, 23 |

The other functions differ equally in both builds, as ADR-0149 says, or not at all.

glibc is LGPL, so its source is neither read nor translated here.

## Decision

1. **The Bessel functions are managed code on x86-64 Linux**, translated from FreeBSD msun's `e_j0.c`, `e_j1.c` and `e_jn.c` (Sun's
   permissive licence, in `THIRD-PARTY-NOTICES.txt`). msun as it is differs from jq on 0.5 to 2% of arguments. A search over every way to
   split its polynomials, compared with jq's answers only, found one order that never differs: neighbouring terms in pairs, from the lowest
   power up (`PairwisePolynomial`). The answers at zero, infinity and negative orders were measured too.
2. **`jn` of the order C makes of `nan` (the smallest int) still calls the machine's library.** C steps past the end of an int there.
3. **`cbrt` stays the machine's.** glibc's algorithm is its own, and no permissively licensed source of it is known. The candidates are
   worse: msun's `cbrt` differs from jq on 21,012 of the 40,000 arguments and CORE-MATH's correctly rounded one on 20,928, against 7,775
   for the `amd64v3` build and none for the plain one. Either would make `3 | cbrt` match and so turn the test green, while moving more
   answers away from jq's, on every machine where they match today.
4. **`hypot`, `exp2` and `exp10` stay the machine's** and are listed in `KnownDifferences.txt`.
5. **Other processors and systems do not change.** jq's own build for them was not measured here.

## Consequences

On x86-64 Linux the six Bessel functions give jq's bits with either build: no difference on the 40,000 arguments above, nor on 10,770
more at every threshold, from 5e-324 to 1.8e308, with orders -3 to 150.

On a machine with the `amd64v3` libc6 the last digit of `3 | cbrt` still differs (jq 1.4422495703074083, snip 1.4422495703074085). So
`JqDifferentialTests` compares `cbrt` with jq only on Windows, as it does `erf` and `tgamma` (decided by Stewart, 2026-12-24). A wrong `cbrt`
on Linux or macOS would therefore not show in that test. `KnownDifferences.txt` keeps the difference.

A row for all systems compares the Bessel functions by themselves, and passed on GitHub's runner (run 51664188566: AMD EPYC 9V74, libc6 2.43-2ubuntu2.8 `amd64v3`).

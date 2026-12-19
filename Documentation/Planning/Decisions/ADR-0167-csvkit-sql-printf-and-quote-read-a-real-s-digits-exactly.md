# ADR-0167 — Snip.Csvkit.Sql's printf() and quote() read a REAL's digits exactly

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-317)

## Context

SQLite 3.50.4's `printf()` writes a REAL from 18 or 19 significant digits, rounded half up to what the conversion asks
for: at most 16 significant digits (`printf('%.20f', 0.1)` is `0.10000000000000000000`), or all of them with the `!`
flag (`0.1000000000000000055`). `quote()` writes a REAL whose 15-digit text does not read back with every digit
(`quote(1e16+2)` is `1.0000000000000002e+16`). All of this was observed from the sqlite3 3.50.4 shell; `printf.html`
and `lang_corefunc.html` do not say how the digits are found, and Snip.Csvkit.Sql reads no SQLite source.

The observed digits past the 17th are not the exact value's: SQLite computes them in floating point, so
`quote(0.1+0.2)` is `3.000000000000000445e-01` where the exact value starts `3.0000000000000000444089`, and
`quote(pi())` ends `...793116` where the exact value, truncated, ends `...793115`. Matching those last digits would
mean copying SQLite's arithmetic step by step, which is its source, not its documentation.

## Decision

- `Functions/Scalar/SqlDecimalDigits` reads a double's exact value (`System.Numerics.BigInteger`) to 19 significant
  digits, or 18 when the first 19 pass 9223372036854774784 (the largest double below 2^63; where the 18 and 19 split falls is observed), truncated.
  Conversions round those digits half up to at most 16 (26 with `!`).
- Every output of at most 17 significant digits matches SQLite unless its rounding hinges on the 18th or 19th digit: `%f`, `%e` and `%g` with any precision and
  without `!`, and `quote()` of every REAL whose 15-digit text reads back. Digits 18 and 19, written only by the `!`
  flag and by `quote()` when 15 digits do not read back, can differ from SQLite's in the last place. Tests pin the rows
  observed to match; no test pins a row that differs.

## Consequences

- No SQLite source is read, as the library's CLAUDE.md requires.
- A script that compares `printf('%!.20e', x)` or `quote(x)` text byte for byte against SQLite can see a last-digit
  difference; both read back to the same double.

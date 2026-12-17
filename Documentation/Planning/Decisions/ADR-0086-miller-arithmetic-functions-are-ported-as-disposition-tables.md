# ADR-0086: Miller's arithmetic functions are ported as its own disposition tables

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-189)

## Context

Miller 6.24.0's arithmetic class (`+ - * / // % ** .+ .- .* ./`, the bit operators, `bitcount`,
`pow`, `madd msub mmul mexp`) decides what each pair of operand types gives in a matrix per
operator in `pkg/bifs` (`arithmetic.go`, `bits.go`, `mathlib.go`). The matrices are not regular:
`"" .* 3` is `-3`, `@absent / 2` is `0` but `@absent ./ 2` is `2`, `@absent & 1.5` is an error,
and `6 % -3` is `-3`. Go's integer semantics differ from C#'s: a shift by 64 or more (or by a
negative count) gives 0 or -1, `MinInt64 % -1` is 0, and `MinInt64 / -1` wraps instead of throwing.
Miller is BSD-2-Clause, so its source may be translated.

## Decision

- Each operator's matrix is transcribed as nine rows of nine one-letter codes (compute, left,
  right, negated right, absent, empty, int zero, float zero, type error) in Miller's own row and
  column order, leaving out the bytes, funct and null types snip has no value for
  (`ArithmeticDispositions`). Operators whose matrices agree share one table.
- The int and float halves of each operation are translated from Go one for one, keeping Go's
  overflow checks exactly (`0 - MinInt64` stays an int, `MinInt64 + MinInt64` is int 0), and
  guarding the C# cases that would throw or mask a shift count.
- A type error is `MillerValue.Error`, which prints `(error)` as mlr does.
- Every expected value in the tests was measured on the pinned mlr 6.24.0 with
  `mlr -n put 'end{print typeof(...); print ...}'`.

## Consequences

The tables read side by side with Miller's source, so a later difference is found by comparing
one row. The dispatch goes through lookup arrays of explicitly constructed delegates, which keeps
every method inside the complexity gate.

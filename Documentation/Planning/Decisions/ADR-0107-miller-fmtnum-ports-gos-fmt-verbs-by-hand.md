# ADR-0107: Miller's fmtnum ports Go's fmt verbs by hand

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-192)

## Context

Miller 6.24.0's conversion class (`boolean float int string hexfmt fmtnum fmtifnum joink joinv
joinkv splita splitax splitnv splitnvx splitkv splitkvx bytes`) reads numbers with Go's
`strconv.ParseInt`, `ParseUint` and `ParseFloat`, and `fmtnum` formats with Go's `fmt.Sprintf`
after `pkg/mlrval/mlrval_format.go` rewrites the C-style format (`%08.3lf`, `%lld`, `%i`, `%_d`).
.NET's own number formatting differs from Go's: it rounds `2.5` with `F0` differently, has no
`%#g`, no `%O`, and no `%!verb(type=value)` text for a directive that does not fit its argument.
Miller is BSD-2-Clause, so its source may be translated.

## Decision

- Go's parsing rules are ported in `MillerIntegerText` (base prefixes, a leading 0 as octal,
  unsigned wrap-around, no underscores) and `MillerFloatText` (`inf`, `infinity`, `nan`, hex
  floats with a `p` exponent, overflow refused).
- Go's `fmt` is ported for one directive and one argument: flags, width and precision
  (`GoFormatDirective`), `fmtInteger` and `fmtFloat` (`GoNumberDirectives`), `strconv`'s `e`, `f`
  and `g` forms on the exact decimal expansion of the double with half-to-even rounding
  (`GoDecimalDigits`, `GoFloatText`), and the bad-verb, `NOVERB` and `EXTRA` texts (`GoSprintf`).
- `%_d` and `%_f` group thousands with commas, as Go's English message printer does. Miller picks
  the printer's language from `LANG`; snip always groups as English, since a function reads no
  environment except through its context's seams.
- A formatted result is typed as Miller types it (`TryFromIntString`, `TryFromFloatString`):
  an int or float when Go reads the text back as one, otherwise a string. A float whose text
  inference would call an int (`4`, `+Inf`) is made a float from its value, which prints the same.
- `string` of a map or array writes Miller's multi-line JSON (`MillerValueText`).
- `bytes`, and `string` of a bytes value, wait for a bytes value kind in `Snip.Miller.Records`
  (filed as its own tasks). When a format has no `%` or more than one, `fmtnum` gives `(error)` as
  Miller does, and prints `mlr: unhandled format string ...` to stdout for each number, on every
  call, through `MillerFunctionContext.StandardOutput` (BL-250). The line goes out at once, ahead
  of the records and `print` text still held.

## Consequences

`fmtnum` matches mlr 6.24.0 byte for byte on every format measured, including the odd ones
(`%5.` gives `%!.(string=   17)`). Snip's typeof of a formatted value can still differ where
Miller's from-string inference and snip's differ (a zero-padded float such as `00004`).

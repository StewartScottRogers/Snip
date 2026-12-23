# ADR-0259: Miller's string functions match regexes without backtracking

- Status: Accepted; its regex engine and error texts replaced by ADR-0263
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-632)

## Context

This refines ADR-0115, under which a pattern given to a Miller string function runs on .NET's `Regex`. That engine
backtracks by default, so a pattern such as `(a+)+$` can take time exponential in the text. Go's engine takes linear
time, and mlr answers at once. The verbs `sub`, `gsub` and `ssub` now give the same functions patterns and records that
may come from anyone.

Go also refuses what only a backtracking engine can match. Measured with mlr 6.24.0, exit 1 each:

| Pattern | mlr's message after `mlr: error parsing regexp: ` |
|---|---|
| `x(?=a)`, `(?!a)b`, `(?>a)`, `(?(1)a\|b)` | ``invalid or unsupported Perl syntax: `(?=` `` and so on |
| `(?<=a)b`, `(?<!a)b` | ``invalid named capture: `(?<=a)b` ``, the rest of the pattern quoted |
| `(a)\1b`, `\k<n>`, `\Ga` | ``invalid escape sequence: `\1` `` and so on |

## Decision

- `String/MillerRegex` of `Snip.Miller.Dsl.Functions` compiles with `RegexOptions.NonBacktracking`, which finds the same match.
- Where .NET refuses a pattern for that option, `GoRefusedRegexSyntax` gives Go's message for the constructs above, and
  .NET's own text stands for anything else.
- Compiled patterns are kept, at most 256, because the functions compile their pattern on every call and this engine costs
  more to build.
- The verbs reach their patterns only through the DSL functions, the field names of `-r` through `strmatch`, so there is
  one dialect. `VerbSurroundings.FindFunction` turns a pattern that does not parse into `VerbStoppedException`.

A match timeout was rejected: mlr has none, and the answer would depend on the machine's load.

## Consequences

`sub`, `gsub`, `regextract`, `regextract_or_else`, `strmatch` and `strmatchx` refuse lookaround and backreferences, as mlr
does; before, snip accepted them. `=~` and the others in `Boolean/`, the regexes other verbs compile themselves (`cut -r`,
`having-fields`, `rename -r`, `reorder`, `nest`, `reshape`) and `MillerRegex` in `Snip.Miller.Verbs.Contracts` still
backtrack. BL-490, which reads every Miller regex as Go does, is to close that and replace `GoRefusedRegexSyntax`.

# ADR-0263 — Go regular expressions run on a shared Go machine behind .NET's Regex

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-490)

## Context

gdu and Miller are written in Go and compile the user's patterns with Go's `regexp`. gdu's filters parsed them as Go does
and wrote a .NET pattern (ADR-0154). Miller handed them to .NET as they were, so `[[:alpha:]]`, `\d`, `\w`, `\b` and `$`
silently matched other text, and six error tables guessed at Go's messages.

Writing a .NET pattern does not go far enough for Miller, whose DSL shows what each group captured:

- `(a*)+` on `aa` captures `aa` in mlr 6.24.0, where .NET's repetition runs once more and captures nothing.
- `\b` is ASCII in Go. .NET can say so only with lookarounds, which `RegexOptions.NonBacktracking` refuses, and `grep`
  needs that option to stay linear (ADR-0256).
- Everywhere else .NET backtracks, so `(a|a)*b` takes exponential time where Go's takes linear time.

Licence: Go's source is BSD-3-Clause (recorded in ADR-0103 and ADR-0243). Go 1.26.10's and 1.27.4's `src/regexp` and
`src/unicode/tables.go` were read. The two releases differ only in the Unicode data and in which script names they accept.

## Decision

- `Shared/GoRegex/Snip.GoRegex.UnitLibrary` holds the one reader of Go patterns. gdu's parser moved there and now gives a
  syntax tree; `GoRegexCompiler` ports Go's compiler and `GoRegexMachine` Go's NFA simulation.
- `CompiledGoRegex` derives from `System.Text.RegularExpressions.Regex` through the same protected members .NET's source
  generator uses, so callers keep `Match`, `Groups` and `Regex` in their signatures.
- `GoRegexVersion` picks Go 1.26 (mlr) or 1.27 (gdu). 1.26 refuses scripts with more than one word (`\p{Old_Italic}`) and
  those newer than Unicode 15.
- Every regular expression of `snip data` compiles through it: the separators, the DSL functions and `=~`, and the verbs.
  Their error tables, `GoRegexSyntax` and `GoRefusedRegexSyntax` are gone, and so is the reference from
  `Snip.Miller.Verbs.Records` to `Snip.Miller.Formats` (ADR-0256).
- Script classes work, from Go 1.27.4's tables (BL-305).
- Go's limits apply to both: 1000 copies, 1000 levels, and a program of 128 MiB.
- This replaces the .NET pattern writer of ADR-0154, the use of .NET patterns in ADR-0100, 0115, 0124, 0126 and 0138, and
  .NET's non-backtracking engine and error texts in ADR-0256 and ADR-0259. The rest of those stands.

## Consequences

- No pattern can make `snip disk` or `snip data` take more than linear time, and the groups are Go's.
- A match costs more than .NET's backtracking engine takes for simple patterns, and about what its non-backtracking one
  does: measured at about 0.1 microseconds a character.
- A code point assigned since Unicode 15 can be read differently from mlr, since the data is newer.

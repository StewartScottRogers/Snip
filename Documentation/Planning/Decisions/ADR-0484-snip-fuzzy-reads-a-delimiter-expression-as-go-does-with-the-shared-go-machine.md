# ADR-0484 — snip fuzzy reads a --delimiter expression as Go does, with the shared Go machine

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-971)

## Context

ADR-0046 gave a `--delimiter` expression to .NET's engine that backtracks. That engine loses count in lazy repetitions of
what can match no text (ADR-0385, ADR-0449): `-d '(?:(?:(?:x)*)+?|)+'` filled the memory until `snip fuzzy` ended. The two
engines also read different syntax, so a pattern could be an expression in one tool and literal text in the other. fzf
0.76.0 is written in Go (go1.27.5) and compiles the value with Go's `regexp`.

## Decision

- `FzfFieldDelimiter` compiles the value with `CompiledGoRegex` (ADR-0263), by Go 1.27's rules. An expression Go refuses
  is literal text, as in fzf's `delimiterRegexp`. This replaces the sentences of ADR-0046 that name .NET's `Regex`.
- Splitting and stripping take the matches Go's `FindAllStringIndex` gives (`FzfDelimiterMatches.FindAll`): an empty match
  right where the previous match ended does not count.

## Consequences

- No delimiter can make splitting take more than the time Go's takes, and lookarounds and backreferences are literal text,
  as in fzf.
- Categories and case folding are .NET's Unicode data (ADR-0263), so a code point assigned since Unicode 15 can be read
  differently from fzf.

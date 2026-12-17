# Snip.Fzf.Query.UnitLibrary

fzf's extended search syntax: exact, prefix, suffix, inverse and OR terms. Part of the fzf port behind `snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- Translated from fzf 0.76.0's `src/pattern.go`, `src/tokenizer.go` and `delimiterRegexp` (MIT); see ADR-0042.
- `FzfQuery.Parse` builds the term sets; `FzfQuery.Match` returns the summed score, one offset per term set
  and, when asked for, positions in runes. Matching goes through `Snip.Fzf.Algorithm`'s `MatchAlgorithms`.
- Field splitting for `--nth` lives in `FzfFieldTokenizer`; `FzfFieldDelimiter.FromOption` reads `-d`.

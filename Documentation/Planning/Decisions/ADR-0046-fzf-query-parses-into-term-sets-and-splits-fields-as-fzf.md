# ADR-0046 — fzf's query parses into term sets and splits --nth fields as fzf does

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-077)

## Context

`Snip.Fzf.Query` (`Original/Fzf/Snip.Fzf.Query.UnitLibrary`) translates fzf 0.76.0's `src/pattern.go`
(`BuildPattern`, `parseTerms`, `extendedMatch`, `iter`) and the field splitting of `src/tokenizer.go`
(`Tokenize`, `Transform`, `StripLastDelimiter`) and `delimiterRegexp` in `src/options.go` (MIT, BL-020).
Measured with the pinned fzf 0.76.0 (`-f`), beyond Fzf.md's Filter mode table: `^main$`, `!^src`, `!.rs$`,
`!'rs`, `foo\ bar`, `'main'`, `rs | go !src`, `| rs` (nothing), `rs |`, `'`, `!`, `^` (everything), `$`
(nothing), `-e 'mn` (fuzzy), `+x ma rs` (nothing), `-n -1` AWK-style and `-n 2 -d '[0-9]+'` with `m` and `m$`.

## Decision

- A query parses into term sets: a candidate matches when every set matches, and a set when its first
  matching term does (an inverse term that does not find its text matches with offset (0, 0) and score 0).
  `+x`/`--no-extended` parses the whole query as one fuzzy (or, under `-e`, exact) term; an empty query has
  no term set and matches everything with score 0.
- fzf's speed paths (the chunk cache, the direct-algorithm shortcut, the pattern cache) do not change an
  answer and are not translated.
- The query is split on runs of spaces after `\ ` becomes a placeholder, as fzf's `" +"` split; the empty
  tokens that split leaves at the ends never make a term, so a plain split without empty entries is used.
- Normal forms use .NET's `string.Normalize` (NFC and NFD) for Go's `x/text/unicode/norm`; case folding uses
  `ToLowerInvariant` for Go's `strings.ToLower`. ADR-0448 replaced `string.Normalize`, which does nothing in the built `snip`.
- A `--delimiter` is a regular expression when it is longer than one rune, holds one of Go's `QuoteMeta`
  metacharacters and compiles with .NET's `Regex`; otherwise it is literal. Go's RE2 and .NET differ in
  syntax at the edges (a pattern only one of them accepts is a regular expression in one and literal in the
  other); BCL only, so .NET's engine decides. ADR-0484 replaced it with Go's syntax and matching.
- Field prefix lengths and match positions count runes (Unicode scalar values), as fzf's do.
- `--nth` ranges are Snip.Fzf.Options' `FzfFieldRange` (a missing bound is open); an open range resolves to
  the same fields fzf's `rangeEllipsis` does.
- A match's positions are given term set by term set in the order the algorithm returns them, as fzf
  collects them; sorting is left to the caller.

## Consequences

Snip.Fzf.Filter (BL-078) parses with `FzfQuery.Parse` and ranks with `FzfQuery.Match`'s score and offsets.

# ADR-0041 — fzf's match algorithms scan the whole text and return range positions for contiguous matches

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-075)

## Context

`Snip.Fzf.Algorithm` (`Original/Fzf/Snip.Fzf.Algorithm.UnitLibrary`) translates fzf 0.76.0's
`src/algo/algo.go` and `normalize.go` (MIT, BL-020). fzf's code carries several speed paths that do not
change an answer: an ASCII/rune prefilter that narrows the text to the span between the first query
character's first occurrence and the last one's last occurrence, specialised v2 loops for one- and
two-character queries, and a reused memory slab. Its exact, prefix, suffix and equal matches return no
positions; fzf's pattern code fills in the run from start to end instead. Measured with the pinned
fzf 0.76.0 (`-f <query> --tiebreak=index`, which orders by score alone): fifteen lines against `fb` in
the default, path and history schemes, nine against `ba` with `--algo=v1` and with `-e`, and `cafe`
against latin text with and without `--literal`; the translation ranks every line as fzf does.

## Decision

- The algorithms scan the whole text, with no prefilter and no one- or two-character special case. The
  prefilter's window starts one character before the first occurrence, so every bonus the matrix reads
  is the same as over the whole text; the special cases compute what the general v2 loop computes.
- v2 falls back to v1 when the text's length times the query's exceeds fzf's slab (100 × 1024 cells),
  as fzf does. fzf's second condition (a query over 1,000 runes) is implied by the first and is not coded.
- A contiguous match (exact, exact boundary, prefix, suffix, equal) returns the positions Start..End-1
  when positions are asked for, as fzf's pattern code does; v1 and v2 return the traced positions.
- Without positions, v2 reports Start as the first occurrence of the query's first character, as fzf
  does when it is not asked for positions.
- The query is given already folded (lower case, normalised) and scheme names are resolved by
  `ScoringScheme.FromName`; the path scheme's delimiters are the platform's separator and `/`, as fzf's.
- Text is split into Unicode scalar values (Go runes); character classes use .NET's `Rune` categories,
  which match Go's `unicode` tables for Ll, Lu, numbers and letters.

## Consequences

Query (BL-077) and Filter (BL-078) call one small surface, `MatchAlgorithms`, with a `MatchSettings`.
A speed path can be added later behind the same surface if a measurement needs it.

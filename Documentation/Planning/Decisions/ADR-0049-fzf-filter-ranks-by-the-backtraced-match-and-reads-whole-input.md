# ADR-0049 — fzf's filter ranks by the backtraced match and reads the whole input first

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-078)

## Context

`Snip.Fzf.Filter` (`Original/Fzf/Snip.Fzf.Filter.UnitLibrary`) translates fzf 0.76.0's `--filter` path of
`src/core.go`, the rank points of `src/result.go` (`buildResult`, `compareRanks`), the reader's line
splitting and the ANSI stripping of `src/ansi.go` (MIT, BL-020). Measured with the pinned fzf 0.76.0
beyond Fzf.md's Filter mode table: each tiebreak on candidates whose scores tie, `--tac` with and without
`--no-sort` and `--tiebreak=index`, an empty query and empty input, `--print-query` without a match,
`--read0`, carriage returns, empty lines, `--ansi`, and `--with-nth`/`--accept-nth` with several and empty
fields.

## Decision

- **The begin, end, chunk and pathname tiebreaks use where the best match begins**, as the measured
  binary does (`a-zz ab` ties with `zzz ab` under `--tiebreak=chunk`; `src/sub/lib.rs` ranks before
  `src/main.rs` under `--scheme=path`). `Snip.Fzf.Query` reports that start only when the query is
  parsed with `WithPositions`; without positions fzf's `FuzzyMatchV2` reports the first occurrence of
  the first query character. The caller parses the filter's query with `WithPositions` on.
- **Ranking:** the points are the score's (65535 minus the score), then one per tiebreak before `index`,
  smaller first, then input position (reversed by `--tac`). Matches stay in input order (reversed by
  `--tac`) under `--no-sort`, for an empty query and for a query of only inverse terms (fzf's
  `sortable`). The pathname tiebreak takes the last `/` or `\` as fzf does; the backslash case is pinned
  only on Windows, where it was measured.
- **Input** is read whole before matching (not under `--no-sort`: see the amendment). A carriage return is dropped only before a newline, an empty
  line is a candidate, and under `--read0` newlines stay inside candidates. Header lines are dropped
  first, then `--tail` keeps the last candidates. Matched and ranked text is decoded as UTF-8; a match
  is printed as the bytes read unless `--ansi` or `--accept-nth` changes it.
- **Fields:** `--with-nth` matches on its fields joined as they are, keeping the last delimiter
  (`foo:bar` with `-d : --with-nth=1` matches `foo:$`); `--accept-nth` joins its fields the same way and
  then drops the delimiter (or, with AWK fields, the blanks) the result ends with. A template
  such as `{1}: {n}` is an `FzfFieldTemplate` (BL-163), filled in the same two places: each placeholder
  loses its own last delimiter, and `{n}` counts every record read, header lines included.
- **ANSI:** `--ansi` strips CSI, charset, OSC and two-character escapes, shift out/in and backspaced
  characters with one .NET regular expression (not the source generator, whose generated members the
  coverage gate would count), after `--with-nth` has chosen its fields from the raw line.
- The settings are a plain `FzfFilterSettings` record; `Snip.Fzf.Filter` references only
  `Snip.Fzf.Query` (which makes `FzfFieldTokenizer` visible to it) and reuses `FzfTiebreak` and
  `FzfFieldRange` from the types that project already exposes.

## Consequences

The wiring task (BL-079) maps fzf's options onto `FzfFilterSettings` and parses the query with
`WithPositions`. Invalid UTF-8 is matched as replacement characters but printed as read.

## Amendment, 2026-12-24: without sorting, matches are printed as they are read (BL-754)

ADR-0425: with `--no-sort` and neither `--tac` nor `--sync` the input is no longer read whole first.

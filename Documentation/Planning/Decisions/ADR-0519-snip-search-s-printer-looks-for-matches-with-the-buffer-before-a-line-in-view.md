# ADR-0519: snip search's printer looks for matches with the buffer before a line in view, as ripgrep's does

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-755)

## Context

ripgrep decides which lines are printed in its searcher and then looks for the matches in them again in its printer. Line by line, the
printer's matcher is given the whole buffer up to the end of the line, and starts at the line (`find_iter_at_in_context` in
`crates/printer/src/util.rs`). So `\A` and `(?-m)^` match only on the first line of a buffer, a PCRE2 `^` does not match on an empty line
after the first, and under `-U --null-data` `^` and `$` see the NULs around a record. A line of context is given by itself. ripgrep's
engine searches bytes, and finds an empty match between the bytes of one character.

## Decision

- A `SearchEvent` tells whether the buffer holds text before its line (`FollowsText`). `PrintedMatchFinder` then puts one line
  terminator before the line, when `RipgrepMatcher.SeesPrecedingText` says that it can matter. That is all `^`, `\A` and `\b` look at, so
  no buffer is copied.
- Under `-U --null-data` a record is tested with the NULs ripgrep's search would see beside it (`SeesAroundRecords`).
- When `RipgrepMatcher.MatchesEmptyAnywhere`, the finder adds an empty match between the bytes of each character.

## Consequences

- A PCRE2 look-behind that reaches further back than the line terminator does not see the line before. Such a line is not selected either.
- `-v` with `--stop-on-nonmatch` no longer differs in the bytes searched as ADR-0340 counted: `PassedOverMatch` passes over the match ripgrep does.

# ADR-0562 — snip search -P takes grapheme clusters and extended classes as rg was measured to

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-1001)

## Context

ADR-0554 left `\X` and `(?[...])` refused. rg 16.0.0's `\X` does not end where .NET's text elements do: any number of regional
indicators are one cluster, only a regional indicator follows one, and a prepending character does not take an emoji. PCRE2's source
is not read.

## Decision

- **The rules of `\X` are rg's, measured**, over every pair and triple of the kinds of character, not .NET's and not UAX #29's. An
  emoji sequence is the one rule that looks further back than one character, and no further than where the repetition of `\X` started.
- **What kind a character is comes from .NET**, by asking `StringInfo` where its text elements end beside a few fixed characters. No
  data is added. Each of 1,114,109 code points then behaved as in rg in fifteen settings, but for the rules above. A unit test counts
  the characters of each kind, so that a .NET with another version of Unicode is noticed; the table of `\X` would then need generating
  from the Unicode Character Database, as `\p`'s is.
- **`\X` is an instruction of the backtracking matcher.** A repetition gives back whole clusters and keeps one thing to go back to,
  however many it took. With `--no-unicode` a cluster is one character, or a carriage return and line feed.
- **`(?[...])` is read into one class** by sets of code points: `!`, then `&`, then `+ | - ^` from left to right. Case is folded in
  each operand before they are combined. Its faults, their offsets and the depth limit of 14 parentheses are rg's.
- **A look-behind refuses some extended classes**, as rg does: one with parentheses or a class in brackets in it has no greatest length
  for PCRE2.
- **The sets one pattern combines may have 4,000,000 ranges together**; more is refused as unsupported, so that no pattern takes long
  to read.

## Consequences

`\C` alone of BL-995's list stays refused. Measure both again when the pinned ripgrep changes: a later PCRE2 pairs regional indicators
and may give extended classes a length.

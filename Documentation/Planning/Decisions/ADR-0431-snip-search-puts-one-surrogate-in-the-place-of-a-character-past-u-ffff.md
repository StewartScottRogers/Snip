# ADR-0431: snip search puts one surrogate in the place of a character past U+FFFF

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-817)

## Context

.NET matches UTF-16 code units, so a character past U+FFFF, such as an emoji, is two characters to it. `.`, a negated class and a negated
property matched each half, so `rg --count-matches .` and `snip search` gave different numbers, `[😀]` could match half of another
character, and `[😀-😂]` was no valid range.

A pattern can be hostile, and so can the text: whatever is done must not make an expression or the time to match it grow without bound, and
must not lose .NET's engine that takes linear time (ADR-0301), which takes no look-around and no large expression. Text without such
characters must not become slower.

## Decision

1. `RustRegexTranslator.Translate`, which `snip find` uses too, writes a class that names a character past U+FFFF as choices of a high and a low
   surrogate beside the rest of the class, and groups such a character before a repetition. High surrogates with the same low ones share a choice.
2. For a text that holds such characters, `snip search` puts one lone surrogate in the place of each, and searches with an expression written for that
   (`Supplementary/` in `Snip.Ripgrep.Matcher.UnitLibrary`). Characters that no part of the pattern tells apart are one kind, and each kind has a surrogate:
   `.` needs one, `\w` two. Places in the matches are mapped back.
3. The second expression is made only when a text first needs it, and not at all when every part of the pattern is a character or a class of
   characters up to U+FFFF, for which .NET is right already.
4. There are 2,048 surrogates. A pattern that tells more kinds apart, that would take more than 5,000,000 steps to sort, or whose expression would
   become longer than 4,000,000 characters is matched as before, with `.` taking such a character for two.

Rejected: writing `.` as `(?:[^\n\uD800-\uDFFF]|[\uD800-\uDBFF][\uDC00-\uDFFF])`, and `\W` in the same way. Every repetition of it becomes a repeated
choice, which takes .NET's stack for each character of a long line, and a few dozen `\W` are too large for the linear engine.

## Consequences

- Each such character matches once, with `-i`, `-w`, `--crlf`, `-U` and beside bytes that are not UTF-8 too. 11,000 random patterns gave rg 16.0.0's
  matches on a file of such characters.
- `\w`, `\d` and `\p{...}` now know the letters and digits past U+FFFF. `\b` and `\B` did not until ADR-0435: .NET has no way to tell it, but by
  a look-around, which the linear engine refuses.
- In `snip find` `.`, a negated property and a negated class that names no such character still take one for two.
- `-P` keeps its own way (ADR-0034), and patterns of bytes (`--no-unicode`, `(?-u)`) are searched as before.

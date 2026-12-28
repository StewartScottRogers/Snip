# ADR-0554 — snip search -P takes script runs and the options J, a and r as rg was measured to

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-995)

## Context

ADR-0536 left `\X`, `\C`, script runs, `(?[...])` and the options `J`, `a` and `r` refused, all of which rg 16.0.0 searches.
PCRE2's source is not read.

## Decision

- **`J`** lets groups share a name. Such a name is all their numbers: a backreference takes the lowest that captured, a condition
  any, a call the lowest, and `-r '$name'` the highest. A pattern that names one goes to the backtracking matcher.
- **`a` and `aD`, `aS`, `aW`, `aP`, `aT`** hold `\d`, `\s`, `\w` with `\b`, and the POSIX classes to ASCII. **`r`** keeps a letter of
  ASCII and one outside it apart when case is ignored; with a backreference the pattern goes to the backtracking matcher.
- **Script runs** are an instruction of the backtracking matcher that looks at what the group matched, and go back when it is no run.
- **The rules of a script run are rg's, not the documentation's.** A black-box search for the states rg goes through found that a run
  that starts with Han settles on Japanese only at a character used by both kana and no other writing system here, on Bopomofo only
  at one used by Bopomofo alone of them, and never on Korean: Han, Hangul, Hiragana is a run for rg. snip does the same. It was
  compared on 4.7 million pairs of characters and 54,000 longer texts.
- **`\C` stays refused.** It matches one byte of a character's UTF-8, and snip matches characters: a match that starts or ends in the
  middle of one has no place in the text, so it cannot be done exactly.
- **`\X` and `(?[...])` stay refused** until BL-1001.

## Consequences

A later PCRE2 may settle script runs otherwise; measure them again when the pinned ripgrep changes. With `--no-unicode` a script run
looks at characters where rg looks at bytes, as the rest of `-P` does (ADR-0034).

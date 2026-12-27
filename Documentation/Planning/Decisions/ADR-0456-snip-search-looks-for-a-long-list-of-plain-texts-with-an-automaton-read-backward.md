# ADR-0456: snip search looks for a long list of plain texts with an automaton read backward

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-844)
- **Changes:** how `RipgrepMatcher` searches for many plain texts; ADR-0352 still says which are refused

## Context

Each line of a `-f` file was one choice in a single .NET expression. For a long list that took much time and memory, where rg takes seconds.
rg reports, at a position, the text that comes first in the list, not the longest, and `SearchValues<string>` does not say which text it found.

## Decision

- From 1,000 patterns on, when all are plain texts and neither `-w`, `-x`, `-P` nor `--no-unicode` is given, no expression is made. A text is
  plain when it has no meta character (or `-F` is given) and no NUL, carriage return, line feed, U+FFFF or half of a surrogate pair.
  Below 1,000 an expression was measured to be as fast or faster.
- The texts are built into an Aho-Corasick automaton of the texts written backward. Reading a searched text from its end tells, at each place,
  which of the texts that start there is first in the list. The matches are then taken from the left, as the expression takes them.
- Letters are folded to one form each when case is ignored (`CaseFolding`), which changes no place in a text.
- Nodes lie in pages of 65,536, so the automaton is never copied as it grows. Building and searching are linear in their input, use no
  recursion, and stop when the command is cancelled.

## Alternatives

- **An automaton read forward.** It finds where matches end, so to know which text starts first at a place it must hold back and compare matches.
- **`SearchValues<string>`.** It gives no index of the text found, and measuring which one matched costs what the search saved.

## Consequences

- Lists with `-w` or `-x`, or with a pattern that is a real expression, take as long as before.
- With case ignored, the patterns are still joined and read once for `--regex-size-limit`.

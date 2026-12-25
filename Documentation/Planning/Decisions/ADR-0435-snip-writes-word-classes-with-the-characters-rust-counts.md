# ADR-0435: snip search and snip find write word classes with the characters Rust's regex crate counts

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-936)

## Context

`\w` in rg 16.0.0 and fd 10.5.2 matches 50,811 of the characters up to U+FFFF. .NET's leaves out 392 of them: spacing and enclosing marks, letter numbers,
the joiners U+200C and U+200D, and the circled letters. .NET's `\b` leaves out the same but the joiners. Past U+FFFF it knows no letter. So `\w+` cut
words of Hindi or Tamil apart, and `-w` found a match inside them.

A class with all of them is easy to write, but .NET treats its own `\w` as a special case, and most text has none of these characters. A boundary between them can only be
told by a look-around, which .NET's linear engine refuses, so that a hostile pattern could take exponential time (ADR-0301).

## Decision

1. `snip search` looks in each text for a word character that .NET does not know (`OtherWordCharacters`). Text without one is searched with the expression as
   before. The look ends at once for text below U+0488.
2. Text with one has an expression of its own, compiled when it is first needed (`WordRewriter`): `\w` and `\W` are classes with the characters written in, and
   `\b` and `\B` look-arounds with that class. Past U+FFFF the class holds the surrogates that stand for letters (ADR-0431).
3. Such an expression has no linear engine when it has a boundary. After 5 seconds of backtracking it is simulated (ADR-0385), in linear time, and not given up.
   Other expressions with a look-around, as of `-w` on other text, are given up after 30 seconds as before.
4. `snip find` writes the classes in always, since names are short. Its `\b` and `\B` stay .NET's: it has neither a time limit nor the simulation.

## Consequences

- The characters matched by `\w`, `\W`, `\b` and `\B`, alone and in classes, are rg's for every code point.
- In text with such characters, patterns with `\b` lose .NET's fast search for the text after it.
- When .NET's Unicode tables become newer than the crate's, new characters differ until the upstream is pinned anew. The tests count them.

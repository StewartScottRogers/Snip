# ADR-0441: snip search, snip json and snip find write some repetitions before a word boundary another way for .NET's engine that backtracks

- Status: Accepted
- Date: 2026-12-25
- Decided by Claude under Stewart's delegation (BL-960, and BL-962 for `snip json` and `snip find`)

## Context

`rg -o '[^a-z]+\b-'` prints ` 12-` for `aa 12-x`. .NET 10.0.16's engine that backtracks finds nothing there, interpreted or compiled; its engine that does not
backtrack is right. A program that uses only `System.Text.RegularExpressions` shows it. A repetition (`+`, `{2,}`, `{1,9}`, greedy or lazy) gives no character back:

- before `\b`, when its class is negated and leaves out nothing but word characters, such as `[^a-z]`, `[^0-9]` or, ignoring case, `[^a]`;
- before `\B`, when it is `\W` or `\D`, however written (`[^\w]`, `\P{Nd}`), or a single character outside words, such as `-`, `[-]` or `\t`.

This is right for `[a-z]+\b` and `\W+\b`, and it looks as if .NET takes the classes above for such ones; its source was not read. Classes that also leave out another
character, such as `[^a-z ]`, are right, and so is what is written as all characters without some, such as `[\s\S-[a-z]]`, or `[\s\S-[^-]]` for `-`.
What .NET reads as such a repetition counts too: `(?:-|)-` is `-{1,2}`.

## Decision

1. `BoundaryRepetitionRewriter` writes these classes as all characters without some. It does so only where a repetition, the end of a group or `|` follows the class and the expression has the boundary
   concerned, and only for the engine that backtracks. All other expressions, such as `\w+\b`, stay as they are.
2. A look-around in place of the boundary was not chosen: it would change every expression with a boundary, and .NET sees through `(?=\b)`.
3. The linear engine keeps the expression as it was, and still takes over after 5 seconds (ADR-0301).
4. The rewriter and the reader of expressions it needs are in `Shared/DotNetRegex`, since three ports use them. They know only .NET's syntax and its own `\w`, `\d` and
   `\b`: Rust's and Oniguruma's meanings are written into the expression before. As the written class matches the same characters, look-arounds, atomic groups and
   conditionals keep their meaning.
5. `snip json` always uses the engine that backtracks, so it rewrites every such pattern, after .NET has parsed it as it was, so that errors stay as they were. `snip find`
   does so where it falls back to that engine, as for `\b{start}`. Since BL-910 it never uses that engine, and rewrites nothing (ADR-0495).

## Consequences

- The matches are rg's, jq's and fd's. These repetitions now backtrack, as they must, and so can take the 5 seconds on a hostile line.
- Once .NET is right, the rewriter can go. Its tests on the expressions then still pass without it.

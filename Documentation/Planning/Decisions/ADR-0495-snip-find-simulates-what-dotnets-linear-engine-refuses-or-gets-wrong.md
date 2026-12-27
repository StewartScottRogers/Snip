# ADR-0495: snip find simulates what .NET's linear engine refuses or gets wrong, with the simulation snip search has

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-910)

## Context

`snip find` asked .NET whether a name matches. Where something that can match no text is repeated, .NET 10 is wrong for some patterns:
on 18 names `(?:b+|){2,}\B` found 1 where fd 10.5.2 finds 14. Where the non-backtracking engine refuses an expression (a look-around such
as `\b{start}`, or a large count), the backtracking engine was used, which ran without end or out of memory on some of those patterns, whatever
its time limit, and backtracks exponentially on others such as `\b{start}(a|a)*c`. fd takes linear time.

`snip search` already follows all ways to match at once for such repetitions (ADR-0385). A port cannot use another port's code.

## Decision

- **The simulation moves to `Snip.RustRegex.Simulation`** in `Shared/RustRegex`, which references `Snip.DotNetRegex` for `PatternAtomReader`.
  It gives its own `SimulatedMatch` and throws `TimeoutException`; `snip search` turns those into its `CapturedMatch` and `PatternSearchException`.
- **`NamePattern` uses it for an expression that repeats what can match no text, and for every expression the non-backtracking engine
  refuses.** It never uses .NET's backtracking engine, and so no longer rewrites repetitions for it, which ADR-0441 had it do.
- **No time limit for `snip find`.** fd has none, and a search takes time linear in the name.
- **What is repeated no times is taken to match no text**, so that counts around it are not written out: `(?:(?:a{0}){1000000}){1000000}`
  would otherwise take 10^12 turns, in both commands.

## Consequences

- `snip search` behaves as before, but for that last pattern's kind, which it read without end.
- A pattern with a look-around or a large count takes more processor time for each name than the backtracking engine took where that did well.

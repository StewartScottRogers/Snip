# ADR-0536 — snip search -P backtracks through a pattern itself when .NET cannot match it as PCRE2 does

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-900)

## Context

ADR-0034 writes a `-P` pattern as a .NET expression and refuses what .NET cannot match as PCRE2 does. .NET has no calls of
a group, no recursion, no backtracking verbs and no non-atomic look-around, it goes through a look-behind from its end, and
it can fail with an exception in a lazy repetition of what matched nothing. rg 16.0.0 searches all of these.

## Decision

`Snip.Ripgrep.Matcher.Pcre2.Backtracking` is a matcher of our own, written from PCRE2's documentation and from what rg
16.0.0 was measured to do (PCRE2's source was not read). `Pcre2ProgramCompiler` writes the parser's tree as instructions,
and `Pcre2Machine` runs them by backtracking.

- **Only patterns that need it go there:** those with a call or recursion, `(*ACCEPT)`, `(*COMMIT)`, `(*PRUNE)`,
  `(*SKIP)` or `(*THEN)`, non-atomic look-around, a condition `(?(R&name)...)`, a look-behind or a lazy repetition that
  .NET matches otherwise. Every other pattern is still a .NET expression, which is faster.
- **It is bounded, so a hostile pattern or text ends with an error.** What to go back to is kept in a list, never in calls
  of the machine, so nothing overflows the stack. One attempt takes at most 10,000,000 steps and one search at most
  `BacktrackingLimit` (ADR-0301): `match limit exceeded`. At most 3,000,000 ways back are kept, and calls inside one
  another at most 750,000 registers between them: `JIT stack limit reached`, which is what rg says of a recursion without
  an end. A program has at most 500,000 instructions. rg's own limits are counted otherwise, so close to them one can give
  up where the other searches.
- **The verbs are frames** that act when matching goes back to them. A call, a negative look-around and the assertion of a
  condition confine them; a positive look-around passes them on. Entering an atomic group or a look-around and leaving it
  forgets the ways back into it, verbs and marks with them.
- **One start optimisation is copied.** PCRE2 skips to the first byte of UTF-8 that all alternatives begin with, so
  `(*COMMIT)abc` matches in `xyzabc`. It changes a result only beside `(*COMMIT)`, so only then is it applied.
- `(?(VERSION>=n.m)...)` is settled as the pattern is read, as version 10.46, which is what rg 16.0.0 answers as, and a
  callout before the assertion of a condition is skipped. Neither needs this matcher.

It was compared with rg 16.0.0 on several thousand random patterns, with and without verbs and calls.

## Consequences

- ADR-0034's list of what is refused is shorter. Still refused: `\X`, `\C`, script runs, `(?[...])`, the options `J`, `a`
  and `r`, more than 3,000 classes, and with `--no-unicode` a byte past 7F. ADR-0554 takes script runs and the options `J`, `a` and `r` off this list.
- A pattern the machine matches takes longer than a .NET expression does, and has no search without backtracking to fall
  back on.

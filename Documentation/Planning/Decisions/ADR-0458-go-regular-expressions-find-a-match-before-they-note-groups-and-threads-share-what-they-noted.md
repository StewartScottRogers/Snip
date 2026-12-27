# ADR-0458 — Go regular expressions find a match before they note groups, and threads share what they noted

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-856)

## Context

`snip disk -X` with a file of 1,000 lines `(a*)*(a|a)*(a+)+b` took a hundred times as long as gdu 6.0.0. The file becomes one pattern of
more than 3,000 groups. `GoRegexMachine` (ADR-0263) gave every thread its own copy of every group's two positions, over 24 KB at each step
that takes a letter. The same pattern without groups matched 70 to 90 times faster, so that copying was nearly all of the time.

gdu never copies: it asks Go only whether there is a match, and Go's machine then notes no groups. .NET's `Regex` does not tell the
`RegexRunner` behind it which of the two its caller asked for.

## Decision

1. **A program with more than 16 groups runs twice.** The first run notes no group: it uses a copy of the steps in which each leads past
   those that only note a position. Only when it finds a match does a second run, from where that match starts, note the groups.
   Up to 16 groups are noted in the only run, which is faster for the short patterns of `snip data`.
2. **Threads share what they noted.** `GoRegexCaptures` is a chain of notes, newest first, so a new thread costs nothing. Once a chain holds
   a note for every eight slots, and four more, it is gathered in one array. What a thread holds stays in proportion to the number of groups,
   however long the text.
3. **A thread is listed only if it can take the next code point.** The others would end at the next step.
4. **No cache of states.** A lazily built automaton (as in RE2) could be faster still, but a hostile pattern can make exponentially many states,
   so it would need a limit and a way to go on without it. The target was met without one.

## Consequences

- Time is still at most in proportion to the text and to the program (and, where groups are noted, to their number, as before). Nothing goes back in
  the text except the one second run, and nothing is kept from one match to the next but the machine's own lists.
- The matches and groups are the same. `GoRegexMachineTests` holds the machine to the plain translation of Go's, kept in the test project as
  `GoRegexCopyingMachine`, on thousands of generated patterns.
- A pattern that notes a group at almost every step and matches, such as `(a){1000}`, takes up to about twice as long as before.
- As before, a match does not look at a cancellation: a port looks between two matches.

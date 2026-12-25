---
id: BL-960
title: Find in snip search what a negated class and then a word boundary match
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-936]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests]
requirement: none
created: 2026-12-25
completed: 2026-12-25
---
# BL-960 — Find in snip search what a negated class and then a word boundary match

## Goal

`snip search` finds a match of a negated class repeated before `\b`, such as `[^a-z]+\b-`, where rg 16.0.0 finds it.

## Context

Found in BL-936 with random patterns; it was so before that task. On the line `aa 12-x`, `rg -on '[^a-z]+\b-'` prints `1: 12-`, and snip prints the
whole line, `1:aa 12-x`: .NET's linear engine says that the line matches, and the one that backtracks finds no match in it. `[^a-z]+?\b-` and
`[[:^alpha:]]+\b{start}` do the same. It looks as if .NET never gives back a character of the repetition when `\b` follows it, which is only right for a
class that holds nothing but word characters or nothing but others; this was not checked in .NET itself.

`snip find` only asks whether a name matches, mostly with the linear engine, so it is likely not concerned.

## Acceptance criteria

- [x] `-on` with `[^a-z]+\b-`, `[^a-z]+?\b-` and `[[:^alpha:]]+\b{start}` on `aa 12-x` gives rg 16.0.0's output in a differential test.
- [x] A search for `\w+\b` on a large file takes no longer than before, within what a second run differs.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- .NET is at fault, proved with a program that uses only `System.Text.RegularExpressions` (.NET 10.0.16): the interpreted and the compiled engine are wrong, the
  one that does not backtrack is right. A repetition (`+`, `{2,}`, `{1,9}`, greedy or lazy, also in a group) gives no character back before `\b` when its class is
  negated and leaves out only word characters (`[^a-z]`, `[^0-9]`, `[^\u00E8-\u00EA]`; ignoring case also `[^a]`), and before `\B` when it is `\W` or `\D`,
  also written `[^\w]` or `\P{Nd}`, or one character outside words, such as `-` (also `(?:-|)-`, which .NET reads as `-{1,2}`). `[^a-z ]`, `[^\W]`, `[\W_]`, `\S`, `.`, `\w`, `\d` and positive classes of several characters are right, as are `$` and look-aheads after them.
- The classes are written as `[\s\S-[a-z]]` for the backtracking engine only (ADR-0441).
- Other ports, not changed: `snip json` gives wrong results and `snip find` does with `\b{start}` and the like (BL-962). `snip data`, `csvgrep -r` and the
  syntaxes of `snip view` are not concerned.
- Random patterns against rg, each with a repetition before a boundary: 15,000 on the last rules, 6,000 of them on the final code, 0 differ; the code before differs in 76 of 400.
- Speed (17 MB, Release, alternating, 30 rounds, median CPU ms before BL-936 / before this task / now): `\w+\b` 2,781 / 2,773 / 2,672 and `\w+` 2,594 / 2,672 / 2,719,
  all within what runs differ, and so in 12 rounds of the final code. `\w+` on text with emoji: 3,023 / 3,180 / 3,211; slower than before BL-936 in 27 of 42 pairs, so
  BL-936 may have cost it some 5%.

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: c9e2cb1c 14f1ad5c af55b009.
- 2026-12-25: Doing -> Done. snip search finds these matches as rg does, and the same fault in snip json and snip find is BL-962

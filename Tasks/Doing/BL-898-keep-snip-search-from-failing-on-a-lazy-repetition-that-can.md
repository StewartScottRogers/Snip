---
id: BL-898
title: Match and never fail on repetitions of what can match no text in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-898 — Match and never fail on repetitions of what can match no text in snip search

## Goal

With the default engine, repetitions of what can match no text find what rg 16.0.0 finds, and none ends with an unhandled .NET exception.

## Context

Found in BL-506. `snip search -o '()+?c|' ac.txt`, on a file that holds `ac`, ends with an unhandled `ArgumentOutOfRangeException` from `System.Text.RegularExpressions`; rg 16.0.0 prints an empty line and `c`. .NET 10 loses count of its captures when it goes back into a lazy repetition that matched nothing, beside a group that captures; others end with `IndexOutOfRangeException`, such as `((?:x|)+?){2}` on an empty text. With `-P` such lazy repetitions are refused since BL-506 (`Pcre2Checks.AddRepetition`). With the default engine, look at writing the repetition otherwise, or at taking the matches without captures when none is asked for.

A counted repetition also gives a wrong match without an error: `-o '(?:|a|aab){0,2}b'` on `aabb` finds `aabb` in rg and `aab`, `b` in snip, as do `{2,4}` and `{1,3}`, because .NET leaves a loop after an empty turn. With `-P` it is written as optional copies (`Pcre2ExpressionWriter.AppendCopies`).

## Acceptance criteria

- [ ] `-o` with `(?:|a|aab){0,2}b`, `(?:|a|aab){2,4}b` and `(?:|a|aab){1,3}b` on `aabb` gives rg 16.0.0's output in unit tests with the default engine.
- [ ] `-o '()+?c|'` on `ac` and `-o '((?:x|)+?){2}'` on `ab` give rg 16.0.0's output, or an error message and exit code 2, in unit tests with the default engine.
- [ ] A few thousand random patterns with lazy repetitions of what can match no text end without an unhandled exception; the count is in Notes.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: d5902dcf e1d6fe70 cc616a40 af55b009.

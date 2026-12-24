---
id: BL-898
title: Match and never fail on repetitions of what can match no text in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching/FileSearcher.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-898 — Match and never fail on repetitions of what can match no text in snip search

## Goal

With the default engine, repetitions of what can match no text find what rg 16.0.0 finds, and none ends with an unhandled .NET exception.

## Context

Found in BL-506. `snip search -o '()+?c|' ac.txt`, on a file that holds `ac`, ends with an unhandled `ArgumentOutOfRangeException` from `System.Text.RegularExpressions`; rg 16.0.0 prints an empty line and `c`. .NET 10 loses count of its captures when it goes back into a lazy repetition that matched nothing, beside a group that captures; others end with `IndexOutOfRangeException`, such as `((?:x|)+?){2}` on an empty text. With `-P` such lazy repetitions are refused since BL-506 (`Pcre2Checks.AddRepetition`). With the default engine, look at writing the repetition otherwise, or at taking the matches without captures when none is asked for.

A counted repetition also gives a wrong match without an error: `-o '(?:|a|aab){0,2}b'` on `aabb` finds `aabb` in rg and `aab`, `b` in snip, as do `{2,4}` and `{1,3}`, because .NET leaves a loop after an empty turn. With `-P` it is written as optional copies (`Pcre2ExpressionWriter.AppendCopies`).

## Acceptance criteria

- [x] `-o` with `(?:|a|aab){0,2}b`, `(?:|a|aab){2,4}b` and `(?:|a|aab){1,3}b` on `aabb` gives rg 16.0.0's output in unit tests with the default engine.
- [x] `-o '()+?c|'` on `ac` and `-o '((?:x|)+?){2}'` on `ab` give rg 16.0.0's output, or an error message and exit code 2, in unit tests with the default engine.
- [x] A few thousand random patterns with lazy repetitions of what can match no text end without an unhandled exception; the count is in Notes.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- 2026-12-24: The pattern cannot be written otherwise for .NET in general (ADR-0385), so `Simulation/` follows such patterns itself, as rg was measured to.
- 2026-12-24: 16,000 random patterns, 64,000 runs against rg 16.0.0: no unhandled exception, none refused, one difference, on which rg panics.
  9,193 of the patterns hold a lazy repetition of what can match no text.
- 2026-12-24: `touches` widened by `FileSearcher.cs`: `PatternTimeoutException` is now `PatternSearchException`, since it also reports that .NET failed.
- 2026-12-24: Also fixed `^?` and `$?` under `--crlf`, where the repetition held for half of the anchor. Filed BL-902 (`snip find`) and BL-903.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: d5902dcf e1d6fe70 cc616a40 af55b009.
- 2026-12-24: Doing -> Done. Delivered: repetitions of what can match no text are simulated (ADR-0385). Fast, differential (Windows and Linux) and quality checks pass.

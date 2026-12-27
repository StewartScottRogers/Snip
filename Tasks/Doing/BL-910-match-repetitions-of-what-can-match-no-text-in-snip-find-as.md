---
id: BL-910
title: Match repetitions of what can match no text in snip find as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-898]
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary/Simulation, Shared/RustRegex/Snip.RustRegex.UnitTests/Simulation, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary/NamePattern.cs, Original/Fd/Snip.Fd.Filters.UnitTests/NamePatternTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-910 — Match repetitions of what can match no text in snip find as fd does

## Goal

`snip find` finds the names fd 10.5.2 finds for patterns that repeat what can match no text.

## Context

Found in BL-898. `NamePattern` asks .NET whether a name matches, and .NET 10 is wrong for some of these patterns. On a folder with 18 names,
`snip find --no-ignore '(?:b+|){2,}\B'` finds 1 where fd finds 14, and `x(?:|(?:c*\b)+?){2}?a` does not find `xa`. Of 7,500 random patterns 5
found other names; none ended with an exception. .NET's backtracking engine can also run without end on such patterns, whatever its time limit
(ADR-0385), and `NamePattern` uses it where the linear engine refuses an expression.

`snip search` follows these patterns with a simulation of its own, `Snip.Ripgrep.Matcher.Simulation` (ADR-0385), which gave rg's output for
16,000 random patterns. A port cannot use another's code, so move it to `Shared/RustRegex`, which can take `PatternAtomReader` from `Shared/DotNetRegex` (BL-962).

## Acceptance criteria

- [ ] `(?:b+|){2,}\B` finds `aabb` and `x(?:|(?:c*\b)+?){2}?a` finds `xa` in unit tests of `NamePattern`.
- [ ] A few thousand random patterns that repeat what can match no text find the same names as fd 10.5.2; the count is in Notes.
- [ ] `snip search` still passes its tests, with the simulation in `Shared/RustRegex`.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- BL-965 measured it again (2026-12-25): with a `\b{start}` in the pattern, so that the engine that backtracks is used, 8 of 12 patterns on which .NET fails ran without end or
  out of memory (limit 2 GB), such as `(?:x|(?:\b|b?)*?x)zz|\b{start}zz` on `xab---cd`. None ended with another exception.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 391fe790 87fe191e 88a85f11 db405df1.

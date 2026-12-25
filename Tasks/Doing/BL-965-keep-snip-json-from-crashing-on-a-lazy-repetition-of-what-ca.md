---
id: BL-965
title: Keep snip json from crashing on a lazy repetition of what can match no text
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Strings.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests]
requirement: none
created: 2026-12-25
completed:
---
# BL-965 — Keep snip json from crashing on a lazy repetition of what can match no text

## Goal

No pattern ends `snip json` with an unhandled .NET exception, and a lazy repetition of what can match no text matches as in jq 1.8.2.

## Context

Found in BL-962 with random patterns; it was so before. `"ab---cd" | test("(?>(?:-*)+?-)x")` prints `false` in jq and ends `snip json` with an unhandled
`IndexOutOfRangeException` from .NET's `RegexInterpreter`. Others match wrongly without an error: `[match("(?:(?:a?)+?b|c)";"g")]` on `aab--bc` finds `aab`, `b`
and `c` in jq, and `aab`, `--b` and `c` in snip. Of 24,000 random patterns with a repetition before a word boundary 4 were wrong so, and 1 of 26,700 ended snip.

BL-898 closed the same fault of .NET 10 in `snip search` with a simulation (ADR-0385), and BL-910 is to share it with `snip find`. It knows neither atomic groups, back-references nor
look-arounds, which jq's patterns can hold, so look first at writing the repetition otherwise, and at least turn .NET's exception into a `Regex failure:` error that `try` catches.
`JqRegexPatience.Ask` is where every question to .NET passes.


## Acceptance criteria

- [ ] The first pattern gives `false`, or an error message and jq's exit code 5, in a unit test.
- [ ] A few thousand random patterns with lazy repetitions of what can match no text end without an unhandled exception; the count and the differences from jq 1.8.2 are in Notes.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 51a8ab9f 76644795 af55b009.

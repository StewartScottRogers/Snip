---
id: BL-965
title: Keep snip json from crashing on a lazy repetition of what can match no text
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Strings.UnitTests, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests, Documentation/Planning/Decisions/ADR-0449-snip-json-writes-lazy-repetitions-of-what-can-match-no-text-another-way.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-25
completed: 2026-12-25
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

- [x] The first pattern gives `false`, or an error message and jq's exit code 5, in a unit test.
- [x] A few thousand random patterns with lazy repetitions of what can match no text end without an unhandled exception; the count and the differences from jq 1.8.2 are in Notes.
- [x] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

- `touches` widened by ADR-0449, its row in the index, and two lines in `KnownDifferences.txt`; no other task in Doing names them.
- `X+?`, where X can match no text, is written `(?:X(?=[\s\S]|\z)){1,2147483646}?` for .NET, and `*?`, `{n,}?`, `{n,m}?` and `??` likewise (ADR-0449). The first pattern gives `false`.
- An exception of .NET's engine, or a match outside the text, is `Regex failure: snip cannot match this pattern: .NET's regular expressions failed on the text`, the form jq
  gives `retry-limit-in-match over`. No pattern is known that still comes to it. A lack of memory keeps its own meaning; none was met after the rewriting.
- Random patterns (Perl generator, up to 3 levels of groups, a lazy repetition of a group in each), in all nine builtin calls with flags, against jq 1.8.2: seeds 965 (5,000), 966 (6,000) and 967
  (6,000). None ended with a .NET exception or the new error. 48 differ, nearly all repetitions with a least number of turns, such as `(a??){2}?`; many differ only in a capture. They are not refused, since nearly
  all such patterns match rightly. In 2,156 jq refuses what snip matches, `target of repeat operator is invalid` for a group with an alternative that is only an anchor or look-around, and in 2 it gives up with `retry-limit-in-match over`. On 3 jq itself ended. 2 took snip longer
  than 40 seconds: one of them ended in 6 seconds alone, and both answer shorter texts, so it is backtracking and not a loop. All but the last is in `KnownDifferences.txt`; ADR-0449 has the last.
- Measured in the other commands with such patterns: `csvgrep -r` ends with the same exception (BL-966); `fuzzy -d` runs out of memory (BL-967); `find` with `\b{start}` in the pattern runs without end or out
  of memory, noted in BL-910. `search` simulates them and `-P` refuses them, `data` and `disk` have an engine of their own and answered. `list` and `view` take no regular expression from the user.

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 51a8ab9f 76644795 af55b009.
- 2026-12-25: Doing -> Done. snip json matches lazy repetitions of what can match no text as jq does, and a failure of .NET's engine is a Regex failure error that try catches.

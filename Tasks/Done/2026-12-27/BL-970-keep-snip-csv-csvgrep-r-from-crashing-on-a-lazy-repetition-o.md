---
id: BL-970
title: Keep snip csv csvgrep -r from crashing on a lazy repetition of what can match no text
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests, Shared/DotNetRegex, Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-970 — Keep snip csv csvgrep -r from crashing on a lazy repetition of what can match no text

## Goal

`snip csv csvgrep -r` answers, and never ends with a .NET exception, for a lazy repetition of what can match no text.

## Context

Found in BL-965. `csvgrep -c 1 -r '(?>(?:-*)+?-)x'` on a file with the lines `h` and `ab---cd` ends with an unhandled `IndexOutOfRangeException` from .NET, whose engine that backtracks loses
count in such repetitions. Of 32 patterns on which .NET alone fails, 6 ended csvgrep badly. ADR-0449 has the way `snip json` writes them, which left none of 17,000 random patterns failing: `(?:X(?=[\s\S]|\z)){1,2147483646}?`
for `X+?`. If `snip csv` can do the same as it translates, move what both need to `Shared/DotNetRegex`; a port cannot use another's code. `PythonRegex.Compile` gives csvgrep the pattern.

## Acceptance criteria

- [x] The pattern above leaves the line out, as it does not match, in a unit test.
- [x] A few thousand random Python patterns with lazy repetitions of what can match no text end without an unhandled exception; the count and seed are in Notes.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- `PythonRegex.Compile` passes the translation through `LazyRepetitionRewriter` (`Shared/DotNetRegex`, ADR-0483). `snip json` now uses the same code, so
  `touches` was widened to the shared library, jq's string builtins, the ADRs and `KnownDifferences.txt`. No other task in Doing named them.
- Measured on .NET 10.0.16 with random Python patterns against a model of CPython's backtracking repeats (there is no Python to run here by the project's
  rules, and csvkit has no release binary), each on 14 texts. Seed 970, 20,000 patterns: unrewritten 43 threw, rewritten 0; 41 answered otherwise than the
  model unrewritten, 2 rewritten; 34 timed out at 500 ms, all beyond the model's step budget too. Seed 971, 20,000 patterns weighted to atomic groups and
  repetitions: unrewritten 155 threw, rewritten 0; 124 timed out, all beyond the model too; 143 answers of 279,095 differ, from greedy repetitions such as
  `(?>-*)*-`. In neither did the rewriting turn a right answer into a wrong one. Some patterns filled gigabytes of memory until the heap was limited.
- Found beyond the task: no task filed, nothing else fixed, one line in `KnownDifferences.txt` (greedy repetitions, endless backtracking).

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 4ad4dddf c922b675 db405df1.
- 2026-12-26: Doing -> Done. csvgrep -r rewrites lazy repetitions of what can match no text with Shared/DotNetRegex (ADR-0483); no exception on 40,000 random patterns.

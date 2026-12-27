---
id: BL-970
title: Keep snip csv csvgrep -r from crashing on a lazy repetition of what can match no text
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests]
requirement: none
created: 2026-12-25
completed:
---
# BL-970 — Keep snip csv csvgrep -r from crashing on a lazy repetition of what can match no text

## Goal

`snip csv csvgrep -r` answers, and never ends with a .NET exception, for a lazy repetition of what can match no text.

## Context

Found in BL-965. `csvgrep -c 1 -r '(?>(?:-*)+?-)x'` on a file with the lines `h` and `ab---cd` ends with an unhandled `IndexOutOfRangeException` from .NET, whose engine that backtracks loses
count in such repetitions. Of 32 patterns on which .NET alone fails, 6 ended csvgrep badly. ADR-0449 has the way `snip json` writes them, which left none of 17,000 random patterns failing: `(?:X(?=[\s\S]|\z)){1,2147483646}?`
for `X+?`. If `snip csv` can do the same as it translates, move what both need to `Shared/DotNetRegex`; a port cannot use another's code. `PythonRegex.Compile` gives csvgrep the pattern.

## Acceptance criteria

- [ ] The pattern above leaves the line out, as it does not match, in a unit test.
- [ ] A few thousand random Python patterns with lazy repetitions of what can match no text end without an unhandled exception; the count and seed are in Notes.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 4ad4dddf c922b675 db405df1.

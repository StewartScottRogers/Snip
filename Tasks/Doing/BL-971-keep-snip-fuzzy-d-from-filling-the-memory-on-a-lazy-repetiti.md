---
id: BL-971
title: Keep snip fuzzy -d from filling the memory on a lazy repetition of what can match no text
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Query.UnitLibrary, Original/Fzf/Snip.Fzf.Query.UnitTests]
requirement: none
created: 2026-12-25
completed:
---
# BL-971 — Keep snip fuzzy -d from filling the memory on a lazy repetition of what can match no text

## Goal

`snip fuzzy -d` splits by any pattern fzf 0.76.0 takes without filling the memory, hanging or crashing.

## Context

Found in BL-965. `echo aabb | snip fuzzy -f a -d '(-{0,2}?)+?[ab]??|-{0,2}x?[^a]*' -n 1` ends with `Out of memory.` (exit 127, with a limit of 2 GB), and so does `-d '(?:(?:(?:x)*)+?|)+'` on `-a-b`.
fzf 0.76.0 answers both at once. `FzfFieldDelimiter` gives the pattern to .NET's engine that backtracks, which loses count in lazy repetitions of what can match no text (ADR-0385, ADR-0449).
`Shared/GoRegex` has an engine for the regular expressions of Go, which `snip data` and `snip disk` use and which answered such patterns.

## Acceptance criteria

- [ ] Both patterns give the output of fzf 0.76.0 in unit tests.
- [ ] A few thousand random delimiters with such repetitions give the output of fzf 0.76.0, or each difference is explained; the count and seed are in Notes.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: f642f76c 1ad1df64 db405df1.

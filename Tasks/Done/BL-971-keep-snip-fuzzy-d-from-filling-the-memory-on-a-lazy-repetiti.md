---
id: BL-971
title: Keep snip fuzzy -d from filling the memory on a lazy repetition of what can match no text
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Query.UnitLibrary, Original/Fzf/Snip.Fzf.Query.UnitTests, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfDelimiterMatches.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfDelimiterMatchesTests.cs, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Templates/FzfFieldText.cs, Original/Fzf/Snip.Fzf.Process.UnitTests/Templates/FzfFieldTextTests.cs, Shared/GoRegex/Snip.GoRegex.UnitLibrary/CLAUDE.md, Shared/GoRegex/Snip.GoRegex.UnitLibrary/GoRegexVersion.cs]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-971 — Keep snip fuzzy -d from filling the memory on a lazy repetition of what can match no text

## Goal

`snip fuzzy -d` splits by any pattern fzf 0.76.0 takes without filling the memory, hanging or crashing.

## Context

Found in BL-965. `echo aabb | snip fuzzy -f a -d '(-{0,2}?)+?[ab]??|-{0,2}x?[^a]*' -n 1` ends with `Out of memory.` (exit 127, with a limit of 2 GB), and so does `-d '(?:(?:(?:x)*)+?|)+'` on `-a-b`.
fzf 0.76.0 answers both at once. `FzfFieldDelimiter` gives the pattern to .NET's engine that backtracks, which loses count in lazy repetitions of what can match no text (ADR-0385, ADR-0449).
`Shared/GoRegex` has an engine for the regular expressions of Go, which `snip data` and `snip disk` use and which answered such patterns.

## Acceptance criteria

- [x] Both patterns give the output of fzf 0.76.0 in unit tests.
- [x] A few thousand random delimiters with such repetitions give the output of fzf 0.76.0, or each difference is explained; the count and seed are in Notes.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- fzf compiles `-d` with Go regexp (go1.27.5), so the value now goes to `CompiledGoRegex` (ADR-0484) instead of .NET; fzf measured first. Empty matches follow Go `FindAll`, in the matcher and in the `{n}` placeholders.
- `touches` widened: the shared empty-match rule sits in Snip.Fzf.Options, the placeholders in Snip.Fzf.Process use it, and two doc lines in Shared/GoRegex now name fzf. No other task in Doing names them.
- Random check: 3000 delimiters with such repetitions, seed 971, built snip against fzf 0.76.0 with the heap held to 512 MB: 0 differences. A first run had 6, all the first two launches of each of 3 threads on a new binary passing the probe's 20 s wait; each answers in 1 s by itself.
- Quality: 0 failing members in Snip.Fzf.Query, Options, Process and Snip.GoRegex.

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: f642f76c 1ad1df64 db405df1.
- 2026-12-26: Doing -> Done. snip fuzzy -d reads and matches its expression as Go does, so no delimiter fills the memory

---
id: BL-078
title: Port fzf's filter mode ranking and printing into Snip.Fzf.Filter
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-075, BL-077]
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Filter.UnitTests, Original/Fzf/Snip.Fzf.Query.UnitLibrary/Snip.Fzf.Query.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Query.UnitLibrary/FzfFieldTokenizer.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-078 — Port fzf's filter mode ranking and printing into Snip.Fzf.Filter

## Goal

Snip.Fzf.Filter runs fzf 0.76.0's headless filter: reads candidates, ranks matches by score and tiebreaks, and prints them with fzf's bytes and exit code.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate the --filter path of src/core.go, src/result.go (sort keys, tiebreak length|chunk|pathname|begin|end|index), src/tokenizer.go (--with-nth, --accept-nth) and src/ansi.go (--ansi strips colour codes for matching). Inputs: candidate lines (newline, or NUL with --read0), --header-lines skipped, --tail keeping the last N, --tac reversing input order; --no-sort keeps input order. Output: each match followed by newline (NUL with --print0), --print-query first; exit 0 with a match, 1 without. Take plain records for the settings so this library does not reference Snip.Fzf.Options (the wiring, BL-079, maps between them). Every row of Fzf.md's Filter mode table is a unit test here.

## Acceptance criteria

- [x] Given candidates and a parsed query (Snip.Fzf.Query), the filter prints matches in fzf's order: score, then the tiebreak list (default length, then index), --no-sort, --tac, --scheme as measured.
- [x] --read0, --print0, --print-query, --header-lines, --tail, --with-nth, --accept-nth and --ansi behave as in Fzf.md's Filter mode table, each pinned by a unit test.
- [x] The filter returns exit 0 when anything matched and 1 when nothing did.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary passes every gate.

## Notes

- Plan: FzfFilter.RunAsync reads the whole input (FzfCandidateReader: newline/NUL split, CR before LF dropped, header lines then --tail), builds FzfFilterItem (with-nth match text, ansi strip, accept-nth/printed bytes), FzfMatchOrder matches and orders, FzfRanking translates buildResult/compareRanks. Settings are the plain record FzfFilterSettings. Decisions in ADR-0047.
- Widened touches to Snip.Fzf.Query's csproj (InternalsVisibleTo Snip.Fzf.Filter.UnitLibrary) and FzfFieldTokenizer.cs (Transform private -> internal), so the filter reuses fzf's field splitting instead of copying it; no task in Doing on origin/work/dark-factory names either file.
- Measured with fzf 0.76.0: every Filter mode table row, each tiebreak on tied scores, --tac with/without --no-sort and index, empty query/input, --print-query without match (prints query, exit 1), --read0 keeps newlines, CR only dropped before LF, --ansi prints stripped text, --with-nth keeps the last delimiter for matching, --accept-nth strips it from the joined result (a/b/ with 2,3 prints b).
- Learned: fzf ranks begin/end/chunk/pathname by the backtraced match start; Snip.Fzf.Query reports it only with WithPositions, so the caller (BL-079) must parse the filter query WithPositions = true (noted on BL-079).
- Pathname with a backslash pinned Windows-only (measured there); other tests are platform-neutral, so CI on Linux/macOS should stay green; the --scheme=path row relies on ScoringScheme's separator per platform.
- Gates: Measure-CodeQuality -Library Snip.Fzf.Filter.UnitLibrary: 100% line, 100% branch, worst CRAP 8, 0 failing (Snip.Fzf.Query also 100/100). dotnet build clean; fast tests green (40 projects, Filter 61 tests).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 64959d5d 08a040c6 0ea9e588 7ef81f3f.
- 2026-12-17: Doing -> Done. Snip.Fzf.Filter runs fzf 0.76.0's headless filter: reads, ranks with every tiebreak, prints with fzf's bytes and exit codes

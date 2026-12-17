---
id: BL-078
title: Port fzf's filter mode ranking and printing into Snip.Fzf.Filter
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-075, BL-077]
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Filter.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-078 — Port fzf's filter mode ranking and printing into Snip.Fzf.Filter

## Goal

Snip.Fzf.Filter runs fzf 0.76.0's headless filter: reads candidates, ranks matches by score and tiebreaks, and prints them with fzf's bytes and exit code.

## Context

fzf is MIT (Documentation/Product/Upstreams/Fzf.md, BL-020), so its Go source at tag v0.76.0 may be read and translated; the pinned fzf 0.76.0 binary decides the right answer (ADR-0002). BCL only. Translate the --filter path of src/core.go, src/result.go (sort keys, tiebreak length|chunk|pathname|begin|end|index), src/tokenizer.go (--with-nth, --accept-nth) and src/ansi.go (--ansi strips colour codes for matching). Inputs: candidate lines (newline, or NUL with --read0), --header-lines skipped, --tail keeping the last N, --tac reversing input order; --no-sort keeps input order. Output: each match followed by newline (NUL with --print0), --print-query first; exit 0 with a match, 1 without. Take plain records for the settings so this library does not reference Snip.Fzf.Options (the wiring, BL-079, maps between them). Every row of Fzf.md's Filter mode table is a unit test here.

## Acceptance criteria

- [ ] Given candidates and a parsed query (Snip.Fzf.Query), the filter prints matches in fzf's order: score, then the tiebreak list (default length, then index), --no-sort, --tac, --scheme as measured.
- [ ] --read0, --print0, --print-query, --header-lines, --tail, --with-nth, --accept-nth and --ansi behave as in Fzf.md's Filter mode table, each pinned by a unit test.
- [ ] The filter returns exit 0 when anything matched and 1 when nothing did.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 64959d5d 08a040c6 0ea9e588 7ef81f3f.

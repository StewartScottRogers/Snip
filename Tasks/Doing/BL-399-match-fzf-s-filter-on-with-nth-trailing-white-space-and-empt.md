---
id: BL-399
title: Match fzf's --filter on --with-nth trailing white space and empty-query --header-lines with --tail
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilter.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-399 — Match fzf's --filter on --with-nth trailing white space and empty-query --header-lines with --tail

## Goal

`snip fuzzy -f` matches the pinned fzf 0.76.0 in two cases BL-354 measured: `--with-nth` match text loses its trailing white space, and an empty query with `--header-lines` and `--tail` skips the header count from the records `--tail` kept.

## Context

Found while building `Snip.Fzf.Session` (BL-354). fzf is MIT (ADR-0003). Measured on 2026-12-18 with fzf 0.76.0, from Git Bash with `MSYS_NO_PATHCONV=1`:

- Input `a b` and `ab`: `fzf -f "'a\ " --with-nth=1` prints nothing, exit 1 (fzf's `transformItem` in `src/core.go` trims the joined fields' trailing white space, keeping any that has a background colour under `--ansi`). `snip fuzzy` prints `a b`, exit 0. Fix in `FzfFilterItem.Create`.
- Input `h1`, `a b`, `c d`, `e f`: `fzf -f '' --header-lines=1 --tail=1` prints nothing, exit 1 (`PassMerger` in `src/merger.go` skips `headerLines` positions of the tail-trimmed snapshot), while `fzf -f e --header-lines=1 --tail=1` prints `e f`. `snip fuzzy` prints `e f`, exit 0, for the empty query. `FzfItemSnapshot.ListedWithoutQuery` in `Snip.Fzf.Session` already follows this rule.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs` pin both measurements above (output and exit code).
- [ ] `dotnet test Original/Fzf/Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 69ae7e8d 1f5d4fcf.

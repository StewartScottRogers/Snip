---
id: BL-406
title: Match fzf's --filter --no-sort ignoring --tail and --ansi colour state carried across lines
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilter.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterSettings.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-406 — Match fzf's --filter --no-sort ignoring --tail and --ansi colour state carried across lines
## Goal

`snip fuzzy -f` matches the pinned fzf 0.76.0 when `--no-sort` (without `--tac` or `--sync`) meets `--tail`, and when `--ansi` colour state runs on from one line into the next.

## Context

Found by BL-399. fzf is MIT (ADR-0049). Measured on 2026-12-18 with fzf 0.76.0, from Git Bash with `MSYS_NO_PATHCONV=1`, on the input `h1`, `a b`, `c d`, `e f`:

- `fzf -f '' --tail=1 --no-sort` prints all four lines, exit 0; `fzf -f '' --header-lines=1 --tail=2 --no-sort` prints `a b`, `c d`, `e f`. With `--tac` or `--sync` added, `--tail` applies again (`fzf -f '' --tail=1 --sync --no-sort` prints `e f`). fzf's `src/core.go` uses a streaming filter when `opts.Filter != nil && !sort && !opts.Tac && !opts.Sync`, and it never applies `--tail`. `snip fuzzy` applies `--tail` always. `FzfFilterSettings` has no `Sync` yet; `FzfFilterMode.FilterSettings` maps the options onto it.
- Under `--ansi`, fzf's `ansiProcessor` carries the colour state at the end of one line into the next (`lineAnsiState`), and `transformItem` starts the first `--with-nth` field from it, so a background colour left open on one line keeps the next line's trailing blanks. `FzfFilterItem.Create` sees one record at a time and starts every line with no colour. Measure before pinning.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs` pin the `--no-sort` and `--tail` measurements above (output and exit code), with and without `--tac` and `--sync`.
- [ ] A test in `Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs` pins fzf's output for a background colour left open at the end of one line with `--with-nth` and `--ansi`, measured first.
- [ ] `dotnet test Original/Fzf/Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 12c56fa9 5f98f338 1f5d4fcf.

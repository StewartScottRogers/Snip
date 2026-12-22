---
id: BL-414
title: Accept fzf's --hscroll in Snip.Fzf.Options
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfHorizontalScrollTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-414 — Accept fzf's --hscroll in Snip.Fzf.Options

## Goal

`snip fuzzy --hscroll` is accepted as fzf 0.76.0 accepts it (it turns horizontal scrolling back on after `--no-hscroll`), and stored so `FzfListSettings.From` reads it.

## Context

fzf 0.76.0 `src/options.go` has `case "--hscroll": opts.Hscroll = true` beside `--no-hscroll`. Snip.Fzf.Options lists only `no-hscroll` in `FzfOptionTable.cs` (line 15), so `--hscroll` fails with `unknown option: --hscroll`. Found by BL-365, whose `FzfListSettings` already folds `hscroll`/`no-hscroll` over `InteractiveOrder`.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Options.UnitTests` parses `--no-hscroll --hscroll` without error and finds `hscroll` after `no-hscroll` in `InteractiveOrder`.
- [x] `dotnet test Original/Fzf/Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green.

## Notes

- 2026-12-21: measured on fzf 0.76.0 (96b2a980): `--hscroll --filter a` exits 0; `--hscroll=1` fails with `unexpected value for --hscroll: 1`, exit 2. On screen (Linux build in WSL under `script`, 40x12, a 73-column line matching at its end): `--no-hscroll --hscroll` scrolls to the match and `--hscroll --no-hscroll` does not, so the last wins, as `FzfListSettings.From` folds them.

- 2026-12-21: narrowed `touches` from all of Snip.Fzf.Options.UnitTests to the one new test file.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 62b05cfc 004654ed.
- 2026-12-21: Doing -> Done. snip fuzzy accepts --hscroll, which undoes an earlier --no-hscroll

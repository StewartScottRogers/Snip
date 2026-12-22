---
id: BL-402
title: Accept fzf's --no-256 as the long form of +2
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-390]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfNo256Tests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-402 — Accept fzf's --no-256 as the long form of +2

## Goal

`snip fuzzy --no-256` is accepted as fzf 0.76.0 accepts it, with the same effect as `+2`.

## Context

fzf 0.76.0's `src/options.go` handles `case "+2", "--no-256": opts.Theme = tui.Default16`. Measured on the pinned fzf.exe 0.76.0: `echo a | fzf --no-256 --filter a` prints `a` and exits 0. Snip's `FzfOptionTable` knows only `+2` (stored under the name `+2`), so `--no-256` fails as an unknown option. Found by BL-390, whose `FzfTheme.From` already applies the `+2` entry of `FzfOptions.InteractiveOrder`; map `--no-256` to the same entry (or rename the stored name to `no-256` and update `FzfTheme`'s case, keeping its tests green).

## Acceptance criteria

- [x] A test in `Original/Fzf/Snip.Fzf.Options.UnitTests/FzfNo256Tests.cs` parses `--no-256 --filter a` with no error.
- [x] A test shows `FzfTheme.From` gives `FzfColorTheme.Default16` as the theme after `--no-256`, as after `+2`.
- [x] `dotnet test Original/Fzf/Snip.Fzf.Options.UnitTests --filter "TestCategory!=Integration"` is green.

## Notes

- 2026-12-21: measured on fzf 0.76.0 with `--filter a`: `--no-256` and `+2` exit 0; `--no-256=1` (`unexpected value for --no-256: 1`), `--256` and `--+2` (unknown options) exit 2. `+2` is now the short form of `no-256`, which stores the `+2` entry, so Snip no longer accepts `--+2`.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: bb7fb5fe 7206114d 393122b8.
- 2026-12-21: Doing -> Done. snip fuzzy accepts --no-256 with the effect of +2

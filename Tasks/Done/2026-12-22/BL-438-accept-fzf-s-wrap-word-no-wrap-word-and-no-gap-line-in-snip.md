---
id: BL-438
title: Accept fzf's --wrap-word, --no-wrap-word and --no-gap-line in Snip.Fzf.Options
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-366]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfWordWrapAndGapLineTests.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-21
---
# BL-438 — Accept fzf's --wrap-word, --no-wrap-word and --no-gap-line in Snip.Fzf.Options

## Goal

`snip fuzzy` accepts `--wrap-word`, `--no-wrap-word` and `--no-gap-line` as fzf 0.76.0 does, and stores them so `FzfAdvancedListSettings.From` reads them.

## Context

fzf 0.76.0's `src/options.go` has all three switches (measured: each exits 0 with `-f a`). `FzfOptionTable.cs` lists none of them, so they are unknown options. `FzfAdvancedListSettings` (BL-366) already folds the names `wrap-word`, `no-wrap-word` and `no-gap-line` over `InteractiveOrder`; its tests build those options by hand. Found by BL-366.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Options.UnitTests` parses each switch without error and finds it in `InteractiveOrder`.
- [x] `dotnet test Original/Fzf/Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green.

## Notes

- 2026-12-21: measured on fzf 0.76.0 (96b2a980): each switch exits 0 with `--filter a`; each with `=1` fails with `unexpected value for --NAME: 1`, exit 2. On screen (Linux build in WSL under `script`, 40x12): `--wrap-word` wraps at words; `--wrap-word --no-wrap-word` still wraps, not at words; `--no-wrap-word` alone and `--wrap-word --no-wrap` do not wrap; the last of `--gap-line` and `--no-gap-line` wins. `FzfAdvancedListSettings.From` folds them the same way.

- 2026-12-21: narrowed `touches` from all of Snip.Fzf.Options.UnitTests to the one new test file.

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 0c04b13a 004654ed.
- 2026-12-21: Doing -> Done. snip fuzzy accepts --wrap-word, --no-wrap-word and --no-gap-line, stored in order for FzfAdvancedListSettings.From

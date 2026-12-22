---
id: BL-405
title: Accept fzf's --bold and --black in Snip.Fzf.Options and carry them to the render settings
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-402]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionSetters.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfOptionsParserTests.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme/FzfStyleSettings.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme/FzfStyles.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/Theme]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-405 — Accept fzf's --bold and --black in Snip.Fzf.Options and carry them to the render settings

## Goal

`snip fuzzy` accepts `--bold` and `--black` (and their `--no-` forms if fzf 0.76.0 has them) as fzf does, and the finder's render settings receive them.

## Context

BL-362 found Snip's option table accepts `--no-bold` but rejects `--bold` and `--black`, so `--black` only reaches `FzfStyleSettings` (Snip.Fzf.Render) through code, not the command line. BL-402 adds `--no-256` to the same table, so this waits for it. Measure each form, ordering against `--no-bold`/`--color=bw`, and error texts with the pinned fzf 0.76.0 before pinning.

## Acceptance criteria

- [x] Tests pin fzf 0.76.0's measured acceptance of `--bold`, `--black` and any `--no-` forms, and where they sit in `FzfOptions.InteractiveOrder` (BL-390).
- [x] `FzfStyles.From` (Snip.Fzf.Render) applies `--black` and `--bold` given on the command line, shown by a test.
- [x] Snip.Fzf.Options stays at 100% line and branch coverage.

## Notes

- 2026-12-21: measured on fzf 0.76.0 (96b2a980): `--bold`, `--no-bold`, `--black` and `--no-black` exit 0 with `--filter a`; each with `=1` fails with `unexpected value for --NAME: 1`, exit 2. On screen (Linux build in WSL under `script`, 60x20, `TERM=xterm-256color`): the last of each pair wins; `--color=bw` before or after `--no-bold` leaves bold off; `--black` draws on ANSI black (0) before or after `--color=bg:1` or `--color=bw`, and with `--no-color`. The forms are stored under their own names, in order, in `InteractiveOrder`; `FzfStyleSettings.From` folds them.

- 2026-12-21: added the Render theme files to `touches`: `FzfStyleSettings.From` reads only `no-bold`, so the second criterion needs it changed. No task in Doing touches them.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 1992ac15 05fc7934 af789322.
- 2026-12-21: Doing -> Done. snip fuzzy accepts --bold, --no-bold, --black and --no-black, and FzfStyles.From applies the last of each

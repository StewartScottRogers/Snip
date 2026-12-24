---
id: BL-784
title: Raise result in snip fuzzy as often as fzf under --sync and after a repeated search action
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-23
completed:
---
# BL-784 — Raise result in snip fuzzy as often as fzf under --sync and after a repeated search action

## Goal

`snip fuzzy` raises `result` once for the first list under `--sync`, and again for a `search(...)` that searches the same text again, as fzf 0.76.0 does.

## Context

Measured on Linux under `script`, 2026-12-23, four lines, three runs each: `--sync --bind 'result:print(r),result-final:print(f),load:print(load),ctrl-y:accept'` gives `load r f` in fzf and `r load r f` in `snip fuzzy`, which also raises `result` for a list still being read. With `--sync` and a key pressed twice for `search(lib)`, fzf gives `r f` for each press and `snip fuzzy` only for the first. fzf waits for the end of the input before it searches under `--sync` (`src/core.go`), and its `search` always asks for a new search (`src/terminal.go`, MIT, ADR-0003).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin both measurements.
- [ ] The fast tests of `Snip.Fzf.Finder.UnitTests` are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-781.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.

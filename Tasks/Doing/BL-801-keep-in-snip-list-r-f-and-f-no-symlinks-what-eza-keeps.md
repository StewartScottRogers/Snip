---
id: BL-801
title: Keep in snip list -R -f and -f --no-symlinks what eza keeps
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Eza/Snip.Eza.Sorting.UnitLibrary, Original/Eza/Snip.Eza.Sorting.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Settings/EzaSettingsBuilder.cs, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-801 — Keep in snip list -R -f and -f --no-symlinks what eza keeps

## Goal

`snip list -R -f` and `snip list -f --no-symlinks` list and walk what eza 0.23.5 does.

## Context

eza is EUPL-1.2: never read its source; measure the pinned binary. Measured on Linux in a container while delivering BL-588 (ADR-0332),
on a directory `dir` holding the files `1` and `2`, the links `broken`, `fl` (to a file), `sl` and `up` (to directories) and the directory `sub`:

- `-R -f dir`: eza lists `1 2 broken fl sl up`, not `sub`, and then walks into `dir/sub:` and what is below it, listed the same way. snip
  prints `1 2` and walks nowhere. `--show-symlinks`, `--no-symlinks` and `-D` beside `-f` change nothing in eza; `-L`, `-l`, `-G`, `-w`
  and `--follow-symlinks` work as without `-f`.
- `-1 -f --no-symlinks dir`: eza lists everything, `sub` and the links included; snip prints `1 2`.
- In a tree this is done: `EzaSettingsBuilder.Filter` asks for `-D` too, which lists everything.

## Acceptance criteria

- [ ] `-R -f` alone and with `-D`, `--show-symlinks`, `--no-symlinks` and `-L 3`, and `-1 -f --no-symlinks`, are measured again and pinned by unit tests to eza's output.
- [ ] `dotnet build` is clean, the fast tests are green and `Measure-CodeQuality.ps1` on every changed library passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: a0866b30 6793d93e.

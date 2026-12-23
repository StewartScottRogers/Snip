---
id: BL-461
title: Make fzf's pathname tiebreak match backwards in Snip.Fzf.Query settings
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Query.UnitLibrary/FzfQuerySettings.cs, Original/Fzf/Snip.Fzf.Query.UnitTests/FzfQuerySettingsTests.cs]
requirement: none
created: 2026-12-21
completed:
---
# BL-461 — Make fzf's pathname tiebreak match backwards in Snip.Fzf.Query settings

## Goal

`--tiebreak=pathname` and `--scheme=path` (whose tiebreaks include it) match from the end of the line, as fzf 0.76.0 does, in both the headless filter and the finder.

## Context

fzf (MIT) reads the criteria from last to first in `src/core.go`: `end` and `pathname` set `forward` to false and `begin` sets it to true, so the first of the three in `--tiebreak` decides. `FzfQuerySettings.From` looks only at `begin` and `end`. Read from fzf's source, not yet measured: measure on the pinned fzf 0.76.0 with a query that matches both in the directory and in the file name, and read the highlighted runes or the ranking.

## Acceptance criteria

- [ ] Tests in `FzfQuerySettingsTests` pin the direction for `pathname` alone, `pathname,begin`, `begin,pathname` and `--scheme=path`, and one ranking measured on the pinned fzf 0.76.0 (command and date in a comment).
- [ ] The fast tests of every `Snip.Fzf.*` project are green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Query.UnitLibrary` passes every gate.

## Notes

Found by BL-378.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fd260eea 45e2bac9.

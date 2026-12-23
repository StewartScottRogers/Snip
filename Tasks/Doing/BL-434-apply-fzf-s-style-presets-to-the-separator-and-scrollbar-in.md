---
id: BL-434
title: Apply fzf's --style presets to the separator and scrollbar in FzfLayoutSettings
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-367]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfLayoutSettings.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/Layout/FzfLayoutSettingsTests.cs]
requirement: none
created: 2026-12-21
completed:
---
# BL-434 — Apply fzf's --style presets to the separator and scrollbar in FzfLayoutSettings

## Goal

`FzfLayoutSettings.From` gives the separator and scrollbar that fzf 0.76.0's `--style` preset leaves, so `snip fuzzy --style=minimal` has neither.

## Context

Found by BL-367. `applyPreset` in fzf's `src/options.go` (v0.76.0, MIT) sets the separator and scrollbar empty for `minimal` and resets both for `default` and `full`; a later `--separator` or `--scrollbar` wins again. `FzfLayoutSettings.Effects` has no `style` entry, so `--style=minimal` still lays out a separator line and a scrollbar column. `FzfInfoSettings.From` (`Snip.Fzf.Render.UnitLibrary/Sections`) already reads `--style` for the separator's text; follow it. Check that the list's own scrollbar setting (`FzfListSettings`) agrees. Measure `--style=minimal` on a pseudo-terminal (`script` in WSL) and read it through `AnsiScreen` before pinning.

## Acceptance criteria

- [ ] Tests in `FzfLayoutSettingsTests` pin the separator and scrollbar for each preset, alone, before and after `--separator` and `--scrollbar`.
- [ ] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Filed by BL-367.
## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c87daf15 4e089a13.

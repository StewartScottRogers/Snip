---
id: BL-434
title: Apply fzf's --style presets to the separator and scrollbar in FzfLayoutSettings
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-367]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfLayoutSettings.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfSeparatorAndScrollbar.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview/FzfPreviewSettings.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfInfoSettings.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/Layout/FzfLayoutSettingsTests.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview/FzfPreviewSettingsTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfStylePresetTests.cs, Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-434 — Apply fzf's --style presets to the separator and scrollbar in FzfLayoutSettings

## Goal

`FzfLayoutSettings.From` gives the separator and scrollbar that fzf 0.76.0's `--style` preset leaves, so `snip fuzzy --style=minimal` has neither.

## Context

Found by BL-367. `applyPreset` in fzf's `src/options.go` (v0.76.0, MIT) sets the separator and scrollbar empty for `minimal` and resets both for `default` and `full`; a later `--separator` or `--scrollbar` wins again. `FzfLayoutSettings.Effects` has no `style` entry, so `--style=minimal` still lays out a separator line and a scrollbar column. `FzfInfoSettings.From` (`Snip.Fzf.Render.UnitLibrary/Sections`) already reads `--style` for the separator's text; follow it. Check that the list's own scrollbar setting (`FzfListSettings`) agrees. Measure `--style=minimal` on a pseudo-terminal (`script` in WSL) and read it through `AnsiScreen` before pinning.

## Acceptance criteria

- [x] Tests in `FzfLayoutSettingsTests` pin the separator and scrollbar for each preset, alone, before and after `--separator` and `--scrollbar`.
- [x] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Filed by BL-367.

Plan and findings:
- `Layout/FzfSeparatorAndScrollbar.cs` folds `--separator`, `--scrollbar`, their `--no-` forms and `--style` once, for `FzfLayoutSettings`, `FzfInfoSettings` and `FzfPreviewSettings`. `touches` widened to those files, their tests, the pseudo-terminal cases and `Fzf.md`.
- `FzfPreviewSettings` ignored `--style`, so `--style=minimal` kept the preview's scrollbar, and it threw on a bare `--scrollbar` (no value). Both are fixed and tested.
- `FzfAdvancedListSettings` (the list's scrollbar) already agreed. BL-440 holds `ListAdvanced`, so it keeps its own fold until BL-699.
- Measured with `FzfStylePresetTests`: fzf 0.76.0 and snip on a Linux pseudo-terminal, whole screens with colours, presets alone, repeated, from `FZF_DEFAULT_OPTS`, and before and after the options they set. `FzfInfoStyle`, `FzfBorderStyles` and `FzfPreviewWindowState` read the presets as fzf does.
- Found and filed as BL-699: with no scrollbar and a right border, one blank column keeps the border's colour.
## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c87daf15 4e089a13.
- 2026-12-23: Doing -> Done. The --style presets set the separator and scrollbar in the layout, info line and preview as fzf does, compared on a pseudo-terminal.

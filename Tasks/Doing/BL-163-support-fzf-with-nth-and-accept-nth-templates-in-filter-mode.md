---
id: BL-163
title: Support fzf --with-nth and --accept-nth templates in filter mode
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-079]
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Filter.UnitTests, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-163 — Support fzf --with-nth and --accept-nth templates in filter mode

## Goal

snip fuzzy -f main --accept-nth={1}x -d / prints `Main.gox` and `srcx` as fzf 0.76.0 does, instead of reporting not yet ported.

## Context

BL-079 maps --with-nth/--accept-nth only as field ranges; a template expression (FzfFieldSelection.Ranges null) answers through NotYetPorted (FzfFilterMode.Handles). Measured: `fzf -f main --accept-nth={1}x -d /` prints `Main.gox`, `srcx`; `--with-nth={1}x -d /` prints `Main.go`. FzfFilterSettings carries ranges only: add the template and apply it in FzfFilterItem.

## Acceptance criteria

- [ ] Templates in --with-nth and --accept-nth give fzf's measured output, covered by Snip.Fzf.Filter.UnitTests and FzfCommandTests.
- [ ] FzfFilterMode.Handles no longer refuses templates.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary,Snip.Fzf.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 82bd3019 9bcb8ec5 b77809fe.

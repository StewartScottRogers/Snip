---
id: BL-592
title: Give the finder's border and list labels their tab stop and colour switch
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-411]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderComposer.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderComposerTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderLabelCaptures.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-592 — Give the finder's border and list labels their tab stop and colour switch

## Goal

In the finder, `--border-label` and `--list-label` expand tabs at `--tabstop` and drop their own colours under `--no-color` and `NO_COLOR`, as fzf 0.76.0 does.

## Context

BL-411 made `FzfBorderPainter` draw colour codes and tabs in labels. `FzfBorderLabel` takes `Tabstop` (default 8) and `Colored` (default on); the section and preview painters set them. `FzfFinderComposer.PaintBorders` (`Snip.Fzf.Finder.UnitLibrary/Loop`) builds the finder border's and the list's labels without them, so set both there from `look.List.List`. BL-411 left it because BL-501 held the `Loop` folder.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Loop/FzfFinderComposerTests.cs` pin, for the border label and the list label, a tab at `--tabstop=4` and a coloured label under `--no-color` drawn with its attributes only.
- [x] `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Filed by BL-411.

BL-433 moved the list's label to `FzfSectionBorderPainter.PaintList`, which sets both; the border label and the tests for both remain.

The border label was the only code left: `FzfFinderComposer.PaintBorders` now sets both from `look.List.List`. Measured with the pinned Linux fzf 0.76.0
(tabs at `--tabstop=4` and the default, a wide character after a tab, a coloured label plain, under `--no-color` and under `NO_COLOR`); the bytes are in
`FzfFinderLabelCaptures.cs`, added to `touches` because the tests compare with it. The list label already matched in every case.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ab6f5789 e5ca9e78.
- 2026-12-23: Doing -> Done. The finder's border label expands tabs at --tabstop and drops its colours under --no-color and NO_COLOR, as the list's already did; both are compared with fzf 0.76.0's own screens.

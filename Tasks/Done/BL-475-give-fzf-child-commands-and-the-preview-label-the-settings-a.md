---
id: BL-475
title: Give fzf child commands and the preview label the settings as changed in Snip.Fzf.Finder
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-380, BL-381]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSession.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Preview/FzfPreviewPart.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderChildEnvironment.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfMatchedOnlyList.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Settings, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitTests/Settings, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderPartTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderChildStateTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-475 — Give fzf child commands and the preview label the settings as changed in Snip.Fzf.Finder

## Goal

Commands the finder runs see `--nth`, `--with-nth` and the preview label as actions last set them, `change-preview-label` redraws the preview's border, and nothing of BL-382 is left standing in for BL-380 or BL-381.

## Context

BL-382 keeps the run-time settings in `FzfRunTimeSettings` (`IFzfSettingsService`, `Settings/`). BL-380 (preview) and BL-381 (command services) were unfinished beside it and held the other files, so these joins remain. fzf 0.76.0 decides (ADR-0002); fzf is MIT (ADR-0003): `environImpl` and `actChangePreviewLabel` in `src/terminal.go`.

- BL-381's `FzfFinderChildEnvironment` reads `FZF_NTH` and `FZF_WITH_NTH` from the options, and `FZF_PREVIEW_LABEL` from `--preview-label`. Read them from `IFzfSettingsService`, whose `Nth` is already spelt as fzf's `RangesToString` spells it (`FzfNthText`); drop the second copy of that spelling.
- `FzfRunTimeSettings.PreviewLabel` is a plain field that starts empty and draws nothing. Keep it in the settings of BL-380's `FzfPreviewPane`.
- `FzfMatchedOnlyList` is replaced by `FzfFinderList` (`session.List`) and used only by `FzfFinderPartTests`; delete it.
- `CommandServices` in the Settings tests stands in for the services BL-381's session provides, and `FzfMousePart` provides an `FzfSectionClicks` of its own that BL-381 also provides; delete both.
- The library's `CLAUDE.md` still lists the `--raw` list as missing, and does not describe `Settings/`, `FzfCandidates.Change`, `FzfFinderSearch.Nth` (call `SearchAgain` after either) or `FzfFinderDisplay.DescribeInfo`.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Finder.UnitTests/Settings` runs `change-nth`, `change-with-nth` and `change-preview-label` and then a command, and its `FZF_NTH`, `FZF_WITH_NTH` and `FZF_PREVIEW_LABEL` are the ones measured on the pinned fzf.
- [x] A test shows `change-preview-label` on the preview's border in the next frame through `AnsiScreen`, as measured on the pinned fzf.
- [x] `FzfMatchedOnlyList` and the Settings tests' `CommandServices` no longer exist, `FzfSectionClicks` is provided once, and the library's `CLAUDE.md` describes `Settings/`.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-382.

From BL-381: `FzfFinderChildEnvironment` already reads `Nth`, `WithNth` and `PreviewLabel` from `IFzfSettingsService`, which the session provides by default, and `PreviewLabel` starts as `--preview-label`. The measurements, the preview's border and the deletions remain.

`touches` widened (no task in Doing names these files): `FzfFinderSession.cs` makes the one `FzfPreviewPane`, so the label can be read and set before the preview part attaches, and `FzfPreviewPart.cs` takes that one.

Measured on fzf 0.76.0 under tmux (60x10, 2026-12-22): after `change-nth(2..)+change-with-nth(2)+change-preview-label( new )` a command gets `2..`, `2` and ` new `, and the border shows ` new `. An empty change gives back the `--nth` and `--with-nth` of the command line, but removes the label.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 6ef47cf9 eff187fd e7a5abca 62a432c8.
- 2026-12-22: Doing -> Done. change-preview-label is drawn on the preview's border, and commands see --nth, --with-nth and the preview label as actions last set them

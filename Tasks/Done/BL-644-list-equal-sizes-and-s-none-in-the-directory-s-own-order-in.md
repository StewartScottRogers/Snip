---
id: BL-644
title: List equal sizes and -s none in the directory's own order in snip list on Unix, and name EXA_ICON_SPACING in its error
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Tree.UnitLibrary, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Settings, Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitTests/Names, Original/Eza/Snip.Eza.UnitTests, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-644 — List equal sizes and -s none in the directory's own order in snip list on Unix, and name EXA_ICON_SPACING in its error

## Goal

On Linux and macOS `snip list` prints entries that sort alike in the order the directory holds them, as eza does, and an invalid `EXA_ICON_SPACING` is named in the error.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found while measuring BL-290 on Linux. `eza -1 -s none .` prints the order of `ls -U`, and `-s size` keeps that order for entries of one size; snip prints both by name, because `Snip.Eza.Tree`'s `FileSystemDirectorySource.ReadEntries` sorts every listing by name before the sorts see it. ADR-0057 has the measured sort rules (equal entries keep the directory's order).
With `EZA_ICON_SPACING` unset and `EXA_ICON_SPACING=y`, `eza -1 --icons=always .` ends with exit code 3 and names `EXA_ICON_SPACING`; snip names `EZA_ICON_SPACING`. `Snip.Eza.Render.Grid.GridRows` shows how the same rule is done for `EXA_GRID_ROWS`.

## Acceptance criteria

- [x] A test off Windows shows `-s none` and `-s size` over entries of one size print the order the directory gives them, and Windows output is unchanged.
- [x] A unit test pins the message for an invalid `EXA_ICON_SPACING`.
- [x] dotnet build is clean, the fast tests are green, and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

- `touches` widened with `EzaDifferentialTests.cs`, for cases that compare the order with eza on one shared tree, and `EzaListingWriter.cs`, one line that asks the walks to reverse ties; no other task in Doing names it.
- `EXA_ICON_SPACING` was already named in the error: BL-689 did it in `EzaSettingsBuilder.VariableName` and pinned it through the command. This task adds the unit test in `Snip.Eza.Render.UnitTests` and changes no code for it.
- Measured on Linux: eza keeps the order of `ls -U` for ties of every sort in a listing, `-r` included, but `-r` reverses them in a tree and in the order `-R` walks into directories (ADR-0344).
- Found and filed: Windows also keeps the directory's order in eza (BL-804), and eza sorts `.` and `..` with the other entries under `-aa` (BL-805).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: a9687d7c 1c4c0e96 da3e4def.
- 2026-12-23: Doing -> Done. snip list keeps the directory's own order off Windows for entries that sort alike, as eza does, and a test pins EXA_ICON_SPACING in its error

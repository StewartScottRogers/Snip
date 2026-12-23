---
id: BL-411
title: Print fzf border labels with ANSI colours and tabs in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-363]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/FzfBorderPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/Labels, Original/Fzf/Snip.Fzf.Render.UnitTests/Borders/Labels, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/FzfBorderLabel.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/FrameText.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfSectionBorderPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview/FzfPreviewPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-411 — Print fzf border labels with ANSI colours and tabs in Snip.Fzf.Render

## Goal

`FzfBorderPainter` draws a label that holds ANSI colour sequences or tabs as fzf 0.76.0's ANSI label printer does: colours over the label style, tabs expanded, cut to the border's width.

## Context

BL-363 (ADR-0166) draws plain-text labels only. fzf's `Terminal.ansiLabelPrinter` (src/terminal.go, v0.76.0, MIT) takes another path when the label has colours (`extractColor`) or a tab: it prints the colour offsets over the label's colour pair (`Result.colorOffsets`, `printColoredString`), expands tabs at the tabstop, and cuts with `trimRight` without the ellipsis. Measure a frame with `--border --border-label=$'\e[31mRED\e[0m\tX'` on a pseudo-terminal (`script` in WSL) and read it through `AnsiScreen` before pinning it. The ANSI reader in Snip.Fzf.Filter (`FzfAnsiCodes`) is in another project: reference it or share it without copying (ADR-0004 allows parts of one upstream to reference each other).

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Borders/Labels` pin a coloured label, a label with a tab, and a coloured label wider than its border, and compare one case against a frame measured on the pinned fzf through `AnsiScreen`.
- [x] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Filed by BL-363, which left colours and tabs in labels out of its scope.

- `touches` widened (no task in Doing named these files): the label carries its tab stop and colour switch (`FzfBorderLabel`), the section and preview painters set them, `FrameText.Print` returns the next column, and `CLAUDE.md` no longer says labels are plain.
- `Borders/Labels/FzfBorderLabelPrinter` prints through `Sections/FzfLabelText`, which already translates `ansiLabelPrinter`, so `Snip.Fzf.Filter` is not referenced.
- Six frames were measured on fzf 0.76.0 (linux_amd64) in a Linux container: colour and tab, coloured and too wide, the same from column 5, `--tabstop=4`, `--no-color`, and a label holding only a reset (fzf cuts that one with the ellipsis, as plain text).
- BL-586 is left: `FzfFinderComposer` does not yet pass `--tabstop` and `--no-color` to `--border-label` and `--list-label`, because BL-501, in Doing, holds the Finder `Loop` folder. Until then those two labels use tab stop 8 and show their colours.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: d2778429 4e089a13.
- 2026-12-22: Doing -> Done. Border labels draw ANSI colours and tabs as fzf 0.76.0 does; six measured frames match

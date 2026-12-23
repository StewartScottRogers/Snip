---
id: BL-441
title: Draw every fzf result row through one painter in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-366]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfLabelText.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfPromptText.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfSectionText.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-441 — Draw every fzf result row through one painter in Snip.Fzf.Render

## Goal

One implementation draws a result row: `FzfSingleLineRowPainter` and `FzfHorizontalScroll` no longer repeat what `ListAdvanced/` does.

## Context

BL-366 could not edit `List/`, so `FzfItemRowPainter`, `FzfLineFitter`, `FzfItemStretches`, `FzfColouredTextWriter` and `FzfGutter` repeat the private parts of `FzfSingleLineRowPainter` and `FzfHorizontalScroll`, and draw every row that they do as well as wrapped, multi-line and frozen ones. No behaviour changes.

## Acceptance criteria

- [x] The sign, stretch, fitting and tab-writing code exists once in `Snip.Fzf.Render.UnitLibrary`.
- [x] Every measured test in `Snip.Fzf.Render.UnitTests/List` and `ListAdvanced` still passes with its captures unchanged.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

- `touches` widened to three files in `Sections/`: they drew the prompt, labels, header and footer with the code that moved to `FzfHorizontalScroll` and `FzfColouredTextWriter`. No other task in Doing names them.
- `touches` also gained the library's `CLAUDE.md`, once BL-439 had landed, to describe the one painter.
- `FzfListPainter`, `FzfSingleLineRowPainter` and `IFzfListRowPainter` are gone: only tests used the plain painter. `FzfAdvancedListPainter` draws every result through `FzfItemRowPainter`, and the `List/` tests now go through it.
- Compared before and after the change on 40,000 generated finder screens (options, sizes, scrolls, colours, wide and combining characters, multi-line items, headers, prompts, labels): every cell equal. Drawing short, long, coloured, wrapped and huge items is no slower.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 161adcca 73ec4259 0b129061.
- 2026-12-23: Doing -> Done. One painter draws every result row; 40,000 generated screens are unchanged. The finder's differential tests run only on Linux, in CI.

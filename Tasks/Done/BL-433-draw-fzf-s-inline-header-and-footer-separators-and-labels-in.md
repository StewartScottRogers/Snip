---
id: BL-433
title: Draw fzf's inline header and footer separators and labels in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-367]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/Inline, Original/Fzf/Snip.Fzf.Render.UnitTests/Sections/Inline, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections, Original/Fzf/Snip.Fzf.Render.UnitTests/Sections, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/FzfBorderPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderComposer.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs, Documentation/Planning/Decisions/ADR-0166-fzf-borders-are-painted-into-the-frame-and-a-label-fzf-starts-left-of-the-screen-lands-where-the-terminal-leaves-it.md]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-433 — Draw fzf's inline header and footer separators and labels in Snip.Fzf.Render

## Goal

A header, header-lines or footer section with an `inline` border is drawn inside the list's border as fzf 0.76.0 draws it: its separator joined to the frame, its label, and its colours on the frame's sides.

## Context

Left out of BL-367, which draws the text of an inline section but not what is around it. In fzf's `src/terminal.go` (v0.76.0, MIT) see `placeInlineStack`, `DrawHSeparator` and `PaintSectionFrame`. Measured on 40 columns, `--list-border --header=H --header-border=inline` draws `├────┤` between the list and the header; Snip leaves that row blank. Labels can be written with the internal `FzfLabelText` (`Snip.Fzf.Render.UnitLibrary/Sections`). Capture frames on a pseudo-terminal as `FzfSectionCaptures` says and compare through `AnsiScreen`.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Sections/Inline` pin the separator, label and side colours for an inline header, header lines and footer, in the default and reverse layouts, with two frames compared against the pinned fzf through `AnsiScreen`.
- [x] `Snip.Fzf.Render.UnitLibrary/CLAUDE.md` no longer lists inline separators as not drawn.
- [x] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Filed by BL-367.

- `touches` widened, no other task in Doing being on fzf: the outermost inline section recolours the list border's own line, so the list's label has to be drawn after it and the finder's composer had to hand the list's border to `FzfSectionBorderPainter.PaintList`; the layout had to say which section is outermost, also when it has no room; `FzfBorderPainter` shares its line, side and label drawing.
- Compared cell by cell with the pinned fzf on a pseudo-terminal, about 170 command lines: every layout and list border, `--no-unicode`, three sections stacked, wide and over-long labels, 3 to 12 rows, 1 to 10 columns, `toggle-header`, `hide-header`, `change-header`, `change-footer` and the label changes, late header lines, previews, and mouse clicks on headers, footers, items and separators. No mouse code needed a change: the layout already counted the separator rows.
- Found and fixed on the way: header lines still to come are blank on the header's background once the first is read; a header or footer indent wider than its window blanks the border beside it; a label fzf starts in column -1 lands in the first column (ADR-0166); the columns left of an input without a border are blanked.
- Differences not about inline sections are BL-694. Snip also accepts `--header-border=inline` with `--header-lines-border=line`, which fzf refuses; the combined option rules already have their own task.
## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1fe06dd0 c1be1fe8 4e089a13.
- 2026-12-23: Doing -> Done. snip fuzzy draws inline header, header-lines and footer separators, labels and side colours as fzf 0.76.0 does.

---
id: BL-433
title: Draw fzf's inline header and footer separators and labels in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-367]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/Inline, Original/Fzf/Snip.Fzf.Render.UnitTests/Sections/Inline, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfSectionBorderPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-21
completed:
---
# BL-433 — Draw fzf's inline header and footer separators and labels in Snip.Fzf.Render

## Goal

A header, header-lines or footer section with an `inline` border is drawn inside the list's border as fzf 0.76.0 draws it: its separator joined to the frame, its label, and its colours on the frame's sides.

## Context

Left out of BL-367, which draws the text of an inline section but not what is around it. In fzf's `src/terminal.go` (v0.76.0, MIT) see `placeInlineStack`, `DrawHSeparator` and `PaintSectionFrame`. Measured on 40 columns, `--list-border --header=H --header-border=inline` draws `├────┤` between the list and the header; Snip leaves that row blank. Labels can be written with the internal `FzfLabelText` (`Snip.Fzf.Render.UnitLibrary/Sections`). Capture frames on a pseudo-terminal as `FzfSectionCaptures` says and compare through `AnsiScreen`.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests/Sections/Inline` pin the separator, label and side colours for an inline header, header lines and footer, in the default and reverse layouts, with two frames compared against the pinned fzf through `AnsiScreen`.
- [ ] `Snip.Fzf.Render.UnitLibrary/CLAUDE.md` no longer lists inline separators as not drawn.
- [ ] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Filed by BL-367.
## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 1fe06dd0 c1be1fe8 4e089a13.

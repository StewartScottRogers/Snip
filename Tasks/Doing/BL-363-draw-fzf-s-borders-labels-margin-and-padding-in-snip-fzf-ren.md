---
id: BL-363
title: Draw fzf's borders, labels, margin and padding in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-362, BL-390, BL-391]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders, Original/Fzf/Snip.Fzf.Render.UnitTests/Borders]
requirement: none
created: 2026-12-18
completed:
---
# BL-363 — Draw fzf's borders, labels, margin and padding in Snip.Fzf.Render

## Goal

`FzfBorderPainter` draws a section's border in every `--border` style with its label and label position, and `FzfInsets` applies `--margin` and `--padding` to a rectangle.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Translate the border drawing of `src/tui/tui.go` and `src/terminal.go` (rounded, sharp, bold, double, block, thinblock, horizontal, vertical, top, bottom, left, right, line, none; the border shape tables, `--border-label`, `--border-label-pos` including the `bottom` and offset forms, label truncation with the ellipsis, wide characters). Sizes come from BL-391's `FzfSizes` (fixed or percent of the available size; percent margins round as fzf does, measured). Output: the cells of a border around a rectangle, and the inner rectangle. Used by every section (list, input, header, preview, footer, the whole screen).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests/Borders` pin every border style at 10x4, a label at each position, a label wider than the border, margin and padding in one to four values and in percent, and compare two cases against frames measured on the pinned fzf through `AnsiScreen`.
- [ ] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` for grapheme clusters, display width from the Options part's `FzfDisplayWidth` (reference Snip.Fzf.Options; do not copy it again). Pure functions from inputs to `ScreenFrame` pieces; no console, no clock (inject a `TimeProvider` where a spinner needs one).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 0038516b 1c293723.

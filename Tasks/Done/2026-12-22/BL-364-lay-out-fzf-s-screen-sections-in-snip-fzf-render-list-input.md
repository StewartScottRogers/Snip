---
id: BL-364
title: Lay out fzf's screen sections in Snip.Fzf.Render: list, input, header, footer and preview rectangles
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-363, BL-391]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout, Original/Fzf/Snip.Fzf.Render.UnitTests/Layout]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-364 — Lay out fzf's screen sections in Snip.Fzf.Render: list, input, header, footer and preview rectangles

## Goal

`FzfScreenLayout.Compute` gives the rectangle of every section for a terminal size and the options, as fzf does for `--layout`, `--height`, `--info`, `--header-first`, `--preview-window`, `--style` and the per-section borders.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Translate `src/terminal.go`'s layout code (`resizeWindows` and its helpers): `--layout=default|reverse|reverse-list`; the info line's place (own line, inline, right, hidden) from `FzfInfoStyle` (BL-390); header and `--header-lines` placement (`--header-first`, `--header-border`, `--header-lines-border`); footer; `--input-border`, `--list-border`, `--no-input`; the preview window at up, down, left, right with absolute or percent sizes, the `next` alternation when too narrow, hidden; `--min-height` and inline height. Each section's rectangle includes its border (BL-363's painter draws it). Measure the geometry of at least these frames on the pinned fzf through a pseudo-terminal at 80x24 and 40x10: default, reverse, `--info=inline`, `--header=H`, `--header-first`, `--preview 'echo x'` at each position, `--border`, `--style=full`. Tests assert the rectangles.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Layout` pin the rectangles for each case above at both terminal sizes, with the measured fzf screen's section positions noted in comments.
- [x] A tiny terminal (1 row, 10 columns) lays out without an exception, as fzf survives it (measured).
- [x] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Delivered (2026-12-18): Layout/ holds FzfScreenLayout.Compute (resizeWindows translated, first frame), FzfLayoutSettings.From, FzfFinderHeight.Rows (--height, --min-height), FzfSectionShapes and FzfLayoutRules. 110 fzf 0.76.0 screens measured under script in WSL (80x24, 40x10, 10x1, 10x5) and replayed through AnsiScreen; a preview printing FZF_PREVIEW_TOP/LEFT/COLUMNS/LINES gave its text window exactly. Measured quirk kept: --min-height=N+ counts two border lines for --header-lines without --header-lines-border (16 rows for --height=20% --header-lines=2 on 24). Not modelled: a previewer started only by bindings (no --preview), the preview layout a later resize keeps, the adaptive ~ height shrinking to the items read (the session's), and ANSI colours in a --separator's width.

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` for grapheme clusters, display width from the Options part's `FzfDisplayWidth` (reference Snip.Fzf.Options; do not copy it again). Pure functions from inputs to `ScreenFrame` pieces; no console, no clock (inject a `TimeProvider` where a spinner needs one).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: c0fcd0ae 3562e4ef 1c293723.
- 2026-12-18: Doing -> Done. FzfScreenLayout.Compute places every fzf section as fzf 0.76.0 does, pinned from measured screens

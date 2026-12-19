---
id: BL-365
title: Draw fzf's result list rows in Snip.Fzf.Render: pointer, marker, highlights and horizontal scroll
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-362, BL-356, BL-350]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Snip.Fzf.Options.UnitLibrary.csproj]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-365 — Draw fzf's result list rows in Snip.Fzf.Render: pointer, marker, highlights and horizontal scroll

## Goal

`FzfListPainter` draws the visible results into a rectangle: the pointer and marker columns, each line's text with the matched characters highlighted, the current line's style, `--ansi` colours, tab expansion and horizontal scrolling that keeps the match in view.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Translate the list drawing of `src/terminal.go` (`printItem`, `printHighlighted`, `displayWidth`, `trimLeft`/`trimRight`, the hscroll rules with `--no-hscroll`, `--hscroll-off`, `--keep-right`, `--scroll-off`), `--pointer`, `--marker`, `--gutter`, `--highlight-line`, `--tabstop`, `--ellipsis`, `--tac` and `--layout=reverse-list` ordering, and `nth` colouring of `--nth` fields. Input is a record of exactly what is drawn (the visible results' texts and match positions from `FzfMatcher`, the cursor, the marks, the scroll offset); wrap, gap, scrollbar, freeze and multi-line items are BL-366's. Expose an extension point (an interface the advanced painters implement, registered by one line each) so BL-366 adds files without editing this folder. Merge ANSI spans (`SgrParser`, BL-350) under the highlight as fzf does.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/List` pin rows for: a plain list with the pointer on the second row, marked rows with `--multi`, a match highlight at the start, middle and end, wide characters at the right edge, a long line scrolled to show the match with and without `--no-hscroll`, `--keep-right`, tabs, `--ansi` text, and the pointer and marker signs from options; two cases are compared with frames measured on the pinned fzf through `AnsiScreen`.
- [x] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` for grapheme clusters, display width from the Options part's `FzfDisplayWidth` (reference Snip.Fzf.Options; do not copy it again). Pure functions from inputs to `ScreenFrame` pieces; no console, no clock (inject a `TimeProvider` where a spinner needs one).

- 2026-12-18 (delivery): `FzfListPainter(settings, styles, rowPainters)` draws `FzfListView` (visible `FzfListItem`s, cursor index, `NthCoversWholeLine`, `ScrollbarColumns`) into an `FzfListArea` of a `ScreenFrame`; `FzfListSettings.From(options, env)` reads `--pointer`, `--marker`, `--gutter`, `--ellipsis`, `--tabstop`, `--hscroll`/`--no-hscroll`, `--hscroll-off`, `--keep-right`, `--highlight-line`, `--style`, `--no-unicode`, the layout and `--no-color`/`NO_COLOR`. `FzfListItem.FromAnsi` parses `--ansi` text with `SgrParser`. Extension point: `IFzfListRowPainter` (`Paints`, `Paint` returning the lines used); the painter asks each given painter in turn and falls back to the single-line row, so BL-366 adds wrap/multi-line/freeze painters as new files.
- `touches` widened by one line: `Snip.Fzf.Options.UnitLibrary.csproj` gains `InternalsVisibleTo Snip.Fzf.Render.UnitLibrary` so the list measures with `FzfDisplayWidth` rather than a copy (no task in Doing touched that file).
- Measured 2026-12-18 with fzf 0.76.0 under `script` in WSL (8x30, keys `zeb`, Tab, Ctrl-C): `--multi` (marked current line, Japanese line cut left behind `··`) and `--multi --ansi --pointer=→ --marker=+ --layout=reverse-list --tabstop=4` (tabs, ANSI colours under the match, both ends cut). Both match `FzfListPainter` cell by cell (`FzfListPainterMeasuredTests`).
- Not here: raw mode's `nomatch` colour (`hidden`), ANSI full-background markers (`FullBg`), `fg:strip`, jump labels, `marker-multi-line` padding (BL-366), and `BoldForce`: styles are merged as resolved `CellStyle`s, so `regular` replaces attributes but `--bold`'s forced bold is not kept apart. Snip.Fzf.Options does not accept `--hscroll` (fzf 0.76.0 does); `FzfListSettings` reads it if stored. The Render CLAUDE.md has no List section yet (BL-363 is editing the library beside this).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: d88d6ef6 1c293723.
- 2026-12-18: Doing -> Done. FzfListPainter draws fzf's list rows (pointer, marker, highlights, --ansi, tabs, wide characters, hscroll/keep-right), matching two fzf 0.76.0 screens cell by cell

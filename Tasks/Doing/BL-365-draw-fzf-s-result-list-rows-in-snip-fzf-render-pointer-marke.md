---
id: BL-365
title: Draw fzf's result list rows in Snip.Fzf.Render: pointer, marker, highlights and horizontal scroll
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-362, BL-356, BL-350]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitTests/List]
requirement: none
created: 2026-12-18
completed:
---
# BL-365 — Draw fzf's result list rows in Snip.Fzf.Render: pointer, marker, highlights and horizontal scroll

## Goal

`FzfListPainter` draws the visible results into a rectangle: the pointer and marker columns, each line's text with the matched characters highlighted, the current line's style, `--ansi` colours, tab expansion and horizontal scrolling that keeps the match in view.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Translate the list drawing of `src/terminal.go` (`printItem`, `printHighlighted`, `displayWidth`, `trimLeft`/`trimRight`, the hscroll rules with `--no-hscroll`, `--hscroll-off`, `--keep-right`, `--scroll-off`), `--pointer`, `--marker`, `--gutter`, `--highlight-line`, `--tabstop`, `--ellipsis`, `--tac` and `--layout=reverse-list` ordering, and `nth` colouring of `--nth` fields. Input is a record of exactly what is drawn (the visible results' texts and match positions from `FzfMatcher`, the cursor, the marks, the scroll offset); wrap, gap, scrollbar, freeze and multi-line items are BL-366's. Expose an extension point (an interface the advanced painters implement, registered by one line each) so BL-366 adds files without editing this folder. Merge ANSI spans (`SgrParser`, BL-350) under the highlight as fzf does.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests/List` pin rows for: a plain list with the pointer on the second row, marked rows with `--multi`, a match highlight at the start, middle and end, wide characters at the right edge, a long line scrolled to show the match with and without `--no-hscroll`, `--keep-right`, tabs, `--ansi` text, and the pointer and marker signs from options; two cases are compared with frames measured on the pinned fzf through `AnsiScreen`.
- [ ] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` for grapheme clusters, display width from the Options part's `FzfDisplayWidth` (reference Snip.Fzf.Options; do not copy it again). Pure functions from inputs to `ScreenFrame` pieces; no console, no clock (inject a `TimeProvider` where a spinner needs one).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: d88d6ef6 1c293723.

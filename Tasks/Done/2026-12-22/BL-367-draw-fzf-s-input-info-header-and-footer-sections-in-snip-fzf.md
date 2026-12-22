---
id: BL-367
title: Draw fzf's input, info, header and footer sections in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-362, BL-364, BL-355]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections, Original/Fzf/Snip.Fzf.Render.UnitTests/Sections, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfLayoutRules.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfScreenLayout.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfScreenLayoutBuilder.Sections.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/List/FzfSingleLineRowPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Render.UnitTests/Layout/FzfScreenLayoutTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-367 — Draw fzf's input, info, header and footer sections in Snip.Fzf.Render

## Goal

`FzfInputPainter`, `FzfInfoPainter`, `FzfHeaderPainter` and `FzfFooterPainter` draw the prompt and query with the cursor, the info line, the header and the footer as fzf does.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Translate the matching code of `src/terminal.go`: `--prompt`, the query with horizontal scroll and the cursor column, `--ghost`, `--no-input`, the info line in each style of `FzfInfoStyle` (`3/10`, `3/10 (2)` with marks, `+S` for sort off... use the exact text measured, `--no-sort`, the loading marker, `--spinner` frames driven by a `TimeProvider`, `--separator` and `--no-separator`), `--info-command` output as the info text (the finder runs the command, this takes the text), `--header` text (with `--ansi` colours), `--header-lines` items, `--header-label`, `--footer`, `--footer-label`, and the per-section labels. Each painter takes its own small input record and `FzfStyles`, and draws into the rectangle `FzfScreenLayout` gives.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Render.UnitTests/Sections` pin each section for a short and an over-long query, each info style, a spinner at two times, the header with lines, the footer, and `--no-input`, with two frames compared against the pinned fzf through `AnsiScreen`.
- [x] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo`, `FzfDisplayWidth` from Snip.Fzf.Options; pure functions from inputs to `ScreenFrame` pieces; inject `TimeProvider` where a spinner needs the time.

`touches` widened on 2026-12-21, no task in Doing touching the files: the layout now reports `HasSeparator` and `ScrollbarColumns` (`FzfLayoutRules.cs`, `FzfScreenLayout.cs`, `FzfScreenLayoutBuilder.Sections.cs`, `FzfScreenLayoutTests.cs`), `FzfSingleLineRowPainter.WriteColoured` is internal so sections reuse it, and the project `CLAUDE.md` says how to compose the painters.

For BL-378: paint borders, input, info (`InputEndColumn` from the painted input), header, footer; pass `HorizontalOffset` back each frame. For BL-411: `FzfLabelText` is already the ANSI label printer.

From the source only, not seen on a measured screen: the `(N%)` progress, `(..)` waiting, `+T*` and `+t*` signs and the dimmed blocked query. BL-434 and BL-433 hold what is left.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: c12e89ca 1c293723.
- 2026-12-21: Doing -> Done. Input, info, header, footer and section border painters match the pinned fzf's measured screens; every gate passes

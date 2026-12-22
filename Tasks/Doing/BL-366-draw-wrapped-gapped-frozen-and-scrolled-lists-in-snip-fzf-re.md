---
id: BL-366
title: Draw wrapped, gapped, frozen and scrolled lists in Snip.Fzf.Render: wrap, gap, scrollbar, freeze and jump labels
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-365]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced]
requirement: none
created: 2026-12-18
completed:
---
# BL-366 — Draw wrapped, gapped, frozen and scrolled lists in Snip.Fzf.Render: wrap, gap, scrollbar, freeze and jump labels

## Goal

`FzfListPainter`'s advanced options draw as fzf does: `--wrap` with `--wrap-sign`, multi-line items (`--read0`, `--no-multi-line`, `--marker-multi-line`), `--gap` and `--gap-line`, `--freeze-left` and `--freeze-right`, the scrollbar (`--scrollbar`, `--no-scrollbar`), `--jump-labels`, `--raw` and `--id-nth` display.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure a frame on a pseudo-terminal and compare through AnsiScreen (ADR-0161) before pinning it. Extends BL-365's painter: add each concern in its own file under `ListAdvanced/` and implement the extension point BL-365's painter exposes; do not edit `List/`. Translate the same part of `src/terminal.go` (`wrapLine`, the gap and scrollbar code, `jumpLabels`). Measure each option's frame on the pinned fzf at 40x10.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests/ListAdvanced` pin, one class per concern, each option's rows with wrapped, multi-line and long items, the scrollbar at top, middle and bottom positions, and jump labels on the first ten rows; two cases are compared with frames measured on the pinned fzf through `AnsiScreen`.
- [ ] `dotnet build Snip.Fzf.Render.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo`, `FzfDisplayWidth` from Snip.Fzf.Options; pure functions from inputs to `ScreenFrame` pieces; inject `TimeProvider` where a spinner needs the time.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: af2a5902 1c293723.

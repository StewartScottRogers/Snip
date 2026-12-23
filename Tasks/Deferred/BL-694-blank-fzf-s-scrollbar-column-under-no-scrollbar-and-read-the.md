---
id: BL-694
title: Blank fzf's scrollbar column under --no-scrollbar and read the list's bar with FzfSeparatorAndScrollbar
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-440]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced/FzfAdvancedListPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced/FzfAdvancedListSettings.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout/FzfSeparatorAndScrollbar.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfStylePresetTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-694 — Blank fzf's scrollbar column under --no-scrollbar and read the list's bar with FzfSeparatorAndScrollbar

## Goal

With no scrollbar, the last column of the list's window is a space in the plain style, as in fzf 0.76.0, and one class reads `--scrollbar` and `--style` for the list, the preview and the layout.

## Context

Found by BL-434 on a pseudo-terminal: with `--style=minimal --border` and `--style=full --no-scrollbar`, the space left of the right border keeps the border's colour in snip (`Ansi 59`), where fzf has the default style. After `resizeWindows` places the list, fzf's `src/terminal.go` (v0.76.0, MIT) prints a space in the last column of every row of `t.window` when `t.scrollbar` is empty. `FzfAdvancedListPainter.Paint` draws that column only when there is a scrollbar. It shows only where the border has a background colour.

`FzfAdvancedListSettings.ApplyScrollbar` still folds `--scrollbar`, `--no-scrollbar` and `--style` itself. `FzfSeparatorAndScrollbar.From` (`Layout/`) does the same for the layout, info line and preview; BL-434 left the list out because BL-440 held `ListAdvanced`.

## Acceptance criteria

- [ ] `FzfStylePresetTests` has the cases `--style=minimal --border` and `--style=full --no-scrollbar`, and they match the pinned fzf on Linux.
- [ ] A test in `Snip.Fzf.Render.UnitTests/ListAdvanced` pins the plain style of the last column without a scrollbar.
- [ ] `FzfAdvancedListSettings` takes the scrollbar from `FzfSeparatorAndScrollbar` and has no fold of its own.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.

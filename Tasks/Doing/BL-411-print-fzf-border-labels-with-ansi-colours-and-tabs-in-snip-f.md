---
id: BL-411
title: Print fzf border labels with ANSI colours and tabs in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-363]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/FzfBorderPainter.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Borders/Labels, Original/Fzf/Snip.Fzf.Render.UnitTests/Borders/Labels]
requirement: none
created: 2026-12-18
completed:
---
# BL-411 — Print fzf border labels with ANSI colours and tabs in Snip.Fzf.Render

## Goal

`FzfBorderPainter` draws a label that holds ANSI colour sequences or tabs as fzf 0.76.0's ANSI label printer does: colours over the label style, tabs expanded, cut to the border's width.

## Context

BL-363 (ADR-0166) draws plain-text labels only. fzf's `Terminal.ansiLabelPrinter` (src/terminal.go, v0.76.0, MIT) takes another path when the label has colours (`extractColor`) or a tab: it prints the colour offsets over the label's colour pair (`Result.colorOffsets`, `printColoredString`), expands tabs at the tabstop, and cuts with `trimRight` without the ellipsis. Measure a frame with `--border --border-label=$'\e[31mRED\e[0m\tX'` on a pseudo-terminal (`script` in WSL) and read it through `AnsiScreen` before pinning it. The ANSI reader in Snip.Fzf.Filter (`FzfAnsiCodes`) is in another project: reference it or share it without copying (ADR-0004 allows parts of one upstream to reference each other).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Render.UnitTests/Borders/Labels` pin a coloured label, a label with a tab, and a coloured label wider than its border, and compare one case against a frame measured on the pinned fzf through `AnsiScreen`.
- [ ] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

Filed by BL-363, which left colours and tabs in labels out of its scope.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: d2778429 4e089a13.

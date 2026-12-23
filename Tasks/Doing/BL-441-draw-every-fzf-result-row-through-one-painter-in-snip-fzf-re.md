---
id: BL-441
title: Draw every fzf result row through one painter in Snip.Fzf.Render
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-366]
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitLibrary/ListAdvanced, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Render.UnitTests/ListAdvanced]
requirement: none
created: 2026-12-21
completed:
---
# BL-441 — Draw every fzf result row through one painter in Snip.Fzf.Render

## Goal

One implementation draws a result row: `FzfSingleLineRowPainter` and `FzfHorizontalScroll` no longer repeat what `ListAdvanced/` does.

## Context

BL-366 could not edit `List/`, so `FzfItemRowPainter`, `FzfLineFitter`, `FzfItemStretches`, `FzfColouredTextWriter` and `FzfGutter` repeat the private parts of `FzfSingleLineRowPainter` and `FzfHorizontalScroll`, and draw every row that they do as well as wrapped, multi-line and frozen ones. No behaviour changes.

## Acceptance criteria

- [ ] The sign, stretch, fitting and tab-writing code exists once in `Snip.Fzf.Render.UnitLibrary`.
- [ ] Every measured test in `Snip.Fzf.Render.UnitTests/List` and `ListAdvanced` still passes with its captures unchanged.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 161adcca 73ec4259 0b129061.

---
id: BL-121
title: Port eza's one-line and grid layouts (-1, -G, -x, -w, COLUMNS) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Grid, Original/Eza/Snip.Eza.Render.UnitTests/Grid]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-121 — Port eza's one-line and grid layouts (-1, -G, -x, -w, COLUMNS) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Grid lays cells out one per line and in eza 0.23.5's grid, down (-G) and across (-x), fitting -w or COLUMNS.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. Measured in Eza.md: -w 20 . gives 'a.txt    src' then 'big.bin'; -x -w 20 . gives 'a.txt  big.bin' then 'src'. The grid takes cells with their display width (escapes and icons excluded) so it does not depend on Names or Colours.

## Acceptance criteria

- [x] One-line (-1) and grid (-G down, -x across) layouts for a given width (-w, COLUMNS, and the fallback when neither is set) reproduce the measured eza 0.23.5 bytes, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes


## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 3a41867f 4ecbba08.
- 2026-12-17: Doing -> Done. eza's -1, -G and -x layouts for -w, COLUMNS and no width reproduce eza 0.23.5's bytes

---
id: BL-126
title: Port eza's LS_COLORS and EZA_COLORS colour schemes (eza_colors(5) keys and globs) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Colours/Environment, Original/Eza/Snip.Eza.Render.UnitTests/Colours/Environment]
requirement: none
created: 2026-12-17
completed:
---
# BL-126 — Port eza's LS_COLORS and EZA_COLORS colour schemes (eza_colors(5) keys and globs) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Colours/Environment overlays LS_COLORS and EZA_COLORS (eza_colors(5): two-letter keys, `*.ext` and other globs, `reset`) on BL-125's default theme, giving the escapes eza 0.23.5 gives.

## Context

Split from BL-120 (second of three: BL-125 theme, BL-126 LS_COLORS/EZA_COLORS, BL-127 --color-scale). eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Take the variables' values as plain parameters (no reference to Snip.Eza.Options). Measured in Eza.md: `EZA_COLORS='*.txt=31'` prints ESC[31ma.txt. Measure precedence (EZA_COLORS over LS_COLORS, globs over kinds and classes), `reset`, malformed entries and every key eza_colors(5) lists through the pinned binary.

## Acceptance criteria

- [ ] LS_COLORS and EZA_COLORS change the theme as eza 0.23.5 does (every eza_colors(5) key, globs, `reset`, precedence, malformed entries), with unit tests pinning the measured escapes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7d63c576 4ecbba08.

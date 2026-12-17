---
id: BL-124
title: Compose Snip.Eza.Render's names, colours and layouts into one renderer that reproduces eza 0.23.5's bytes
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125, BL-126, BL-127, BL-121, BL-122, BL-123]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/EntryListRenderer.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/RenderSettings.cs, Original/Eza/Snip.Eza.Render.UnitTests/Rendering, Original/Eza/Snip.Eza.Render.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-17
completed:
---
# BL-124 — Compose Snip.Eza.Render's names, colours and layouts into one renderer that reproduces eza 0.23.5's bytes

## Goal

Snip.Eza.Render prints a list of entries in eza 0.23.5's one-line, grid, long and grid-details layouts with names, colours and icons combined, ready for EzaCommand (BL-097).

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. This is the remainder of BL-096: compose BL-120 to BL-123 behind one entry point (EntryListRenderer with RenderSettings) and update the project's CLAUDE.md.

## Acceptance criteria

- [ ] One-line, grid (-G, -x, -w, COLUMNS) and long (-l with every column option and --no-* suppression, -h header) layouts reproduce the measured eza 0.23.5 bytes through the composed renderer, with colours, icons, classify marks, quoting and hyperlinks combined, pinned by unit tests under Snip.Eza.Render.UnitTests/Rendering.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes


## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: dcd4694e 4ecbba08.

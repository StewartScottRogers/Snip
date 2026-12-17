---
id: BL-123
title: Port eza's long and grid-details layouts (-l, column options, --no-* suppression, -h header) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125, BL-126, BL-127, BL-121]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Long, Original/Eza/Snip.Eza.Render.UnitTests/Long]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-123 — Port eza's long and grid-details layouts (-l, column options, --no-* suppression, -h header) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Long prints eza 0.23.5's long (-l) table and its grid-details (-l -G) form, with every column option and the -h header.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. Measured in Eza.md: the long header is 'Mode  Size Date Modified    Name'. Cells come from Snip.Eza.Metadata's formatters (BL-092); grid-details reuses BL-121's grid.

## Acceptance criteria

- [x] Long layout (-l with every column option: -b, -B, -g, -H, -i, -m, -u, -U, -S, -o, -Z, -M, -n, --total-size, --smart-group, -t/--time, --changed and every other column option eza --help lists, and every --no-* suppression) and the -h header reproduce the measured eza 0.23.5 bytes, pinned by unit tests.
- [x] Grid-details (-l -G) reproduces the measured bytes, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Measured the pinned eza 0.23.5 Windows x64 binary on a four-entry fixture (every column option, every --no-* option, -h, --time-style, colour) and swept -l -G -w from 10 to 300 with two to nine entries; measured the Linux x86_64 release of the same version under WSL Ubuntu for the Unix-only columns (inode, octal, links, blocks, user, group, flags, security context, Git, Git repo). Pinned in Snip.Eza.Render.UnitTests/Long.
- Plan: Long/ holds LongColumn (eza's column order), LongColumnHeaders (header text, Mode on Windows, alignment), LongColumnChoice + LongColumnSelection (option switches to columns; Windows drops the Unix-only columns, as measured), LongRow/LongListing (styled cells as GridCell), LongTable (widths over rows and header, padding), LongLayout (-l), GridDetailsLayout (-l -G with a width) and LongOutput (chooses between them). Rules and the grid-details header model recorded in ADR-0076.
- Decided: -M, -@, --total-size and --smart-group add no column (measured); their effect is on cells and extra lines, which the hub (BL-124) and Snip.Eza.Metadata supply. --git and --git-repos give a column only when the hub sets LongColumnChoice.Git/GitRepo (eza shows no Git column outside a repository). EZA_GRID_ROWS is left to the hub, which decides whether to ask for grid-details.
- Gates: dotnet build clean, fast tests green (Snip.Eza.Render.UnitTests 563 passed), Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary: 100% line, 100% branch, 0 failing members. Tests take the platform as a parameter, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: e3ac5f21 f526ffbc 4ecbba08.
- 2026-12-17: Doing -> Done. snip list's long (-l, every column option, --no-*, -h) and grid-details (-l -G) layouts reproduce eza 0.23.5's measured bytes in Snip.Eza.Render.Long

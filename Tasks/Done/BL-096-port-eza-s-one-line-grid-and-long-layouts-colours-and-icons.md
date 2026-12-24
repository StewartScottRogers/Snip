---
id: BL-096
title: Port eza's one-line, grid and long layouts, colours and icons into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-096 — Port eza's one-line, grid and long layouts, colours and icons into Snip.Eza.Render

## Goal

Snip.Eza.Render prints entries in eza 0.23.5's one-line, grid (down and across), long and grid-details layouts, with its header, colours, icons, classify marks, quoting and hyperlinks.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Builds on Snip.Eza.Metadata (BL-092). Measured in Eza.md: -w 20 . gives 'a.txt    src' then 'big.bin'; -x -w 20 . gives 'a.txt  big.bin' then 'src'; the long header is 'Mode  Size Date Modified    Name'; --color=always colours source files ESC[1;33m and directories ESC[1;34m; EZA_COLORS='*.txt=31' gives ESC[31m. Colour and icon tables are measured from the binary, never copied from eza's repository.

## Acceptance criteria

- [x] The work was done elsewhere: BL-121 to BL-124, and BL-125 to BL-127 for BL-120, all in `Done`.

## Notes

- 2026-12-17 (lane 3): Split for size before any edit. Snip.Eza.Render.UnitLibrary was an empty project and the goal covers five areas (grid, long, colours, icons and names, composition), too many for one run. Filed as disjoint subfolders so lanes can run them in parallel: BL-120 Colours (also adds the Snip.Eza.Metadata reference), BL-121 Grid, BL-122 Names (after BL-120), BL-123 Long (after BL-120, BL-121), BL-124 composes them and carries this task's whole-layout criterion (after all four). BL-097 now depends on BL-120 to BL-124 instead of BL-096. Seam checked: Snip.Eza.Metadata's EntryMetadata, EntryKind and formatters exist (BL-092 Done). No differential cases here, so no harness check was needed.

Closed by BL-928 as already done elsewhere: BL-121 to BL-124, and BL-125 to BL-127 for BL-120.

The criteria before that, none of them ticked:

- One-line, grid (-G, -x, -w, COLUMNS) and long (-l with every column option and --no-* suppression, -h header) layouts reproduce the measured eza 0.23.5 bytes.
- Colours follow eza's defaults, LS_COLORS and EZA_COLORS (eza_colors(5)), NO_COLOR and --color; --color-scale and its mode are covered.
- --icons (with EZA_ICON_SPACING), -F/--classify, quoting of names with spaces (--no-quotes), --hyperlink and --absolute print as measured.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: dbe9aaab 565d34ae 5823a659 4ecbba08.
- 2026-12-17: Doing -> Deferred. Split into BL-120, BL-121, BL-122, BL-123, BL-124
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: d8af7f32.
- 2026-12-24: Doing -> Done. No open work: done by BL-121 to BL-124, and BL-125 to BL-127 for BL-120 (ADR-0395, BL-928).

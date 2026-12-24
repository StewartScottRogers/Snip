---
id: BL-120
title: Port eza's colours (defaults, LS_COLORS, EZA_COLORS, NO_COLOR, --color, --color-scale) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Colours, Original/Eza/Snip.Eza.Render.UnitTests/Colours, Original/Eza/Snip.Eza.Render.UnitLibrary/Snip.Eza.Render.UnitLibrary.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-120 — Port eza's colours (defaults, LS_COLORS, EZA_COLORS, NO_COLOR, --color, --color-scale) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Colours chooses the ANSI escape for each entry, size, date, user and permission cell as eza 0.23.5 does.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. Measured in Eza.md: --color=always colours source files ESC[1;33m and directories ESC[1;34m; EZA_COLORS='*.txt=31' gives ESC[31m. Colour tables are measured from the binary, never copied from eza's repository. This task adds the Snip.Eza.Metadata project reference to the csproj (EntryKind, EntryMetadata) for the sibling parts.

## Acceptance criteria

- [x] The work was done elsewhere: BL-125 to BL-127, all in `Done`.

## Notes

- 2026-12-17 (lane 3): Split for size before any code. Measuring the pinned eza 0.23.5 showed three separable bodies of work: the default theme with a dozen file classes measured by extension plus the colour choice (BL-125); LS_COLORS/EZA_COLORS with every eza_colors(5) key (BL-126); and --color-scale, whose gradient mode emits 24-bit escapes relative to the listing's range by a formula still to be worked out from the binary (BL-127, the remainder, depending on the other two). The measurements are recorded in BL-125 and BL-127's Context. BL-097, BL-123 and BL-124 now depend on BL-125, BL-126 and BL-127 instead of BL-120; BL-122 (names) on BL-125 and BL-126 only, since --color-scale colours no name.

Closed by BL-928 as already done elsewhere: BL-125 to BL-127.

The criteria before that, none of them ticked:

- Colours follow eza's defaults, LS_COLORS and EZA_COLORS (eza_colors(5)), NO_COLOR and --color (always, auto, never), with unit tests pinning the measured escapes.
- --color-scale (all, age, size) and --color-scale-mode (fixed, gradient) give the measured escapes, pinned by unit tests.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 70d4d0c9 1c52460d 4ecbba08.
- 2026-12-17: Doing -> Deferred. Split into BL-125, BL-126, BL-127
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: cc3a4c41.
- 2026-12-24: Doing -> Done. No open work: done by BL-125 to BL-127 (ADR-0395, BL-928).

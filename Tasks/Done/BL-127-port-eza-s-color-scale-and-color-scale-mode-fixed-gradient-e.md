---
id: BL-127
title: Port eza's --color-scale and --color-scale-mode (fixed, gradient, EZA_MIN_LUMINANCE) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125, BL-126]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Colours/Scale, Original/Eza/Snip.Eza.Render.UnitTests/Colours/Scale, Original/Eza/Snip.Eza.Render.UnitLibrary/Colours/Environment/ColourScheme.cs, Original/Eza/Snip.Eza.Render.UnitTests/Colours/Environment/ColourSchemeTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-127 — Port eza's --color-scale and --color-scale-mode (fixed, gradient, EZA_MIN_LUMINANCE) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Colours/Scale colours the size and age cells for --color-scale (all, age, size) and --color-scale-mode (fixed, gradient), with EZA_MIN_LUMINANCE, as eza 0.23.5 does.

## Context

Split from BL-120 (last of three: BL-125 theme, BL-126 LS_COLORS/EZA_COLORS, BL-127 --color-scale); this is the remainder of BL-120. eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Take settings as plain parameters (no reference to Snip.Eza.Options).

Measured by BL-120's run on Windows (`-l --no-time --no-user --no-permissions --color=always`, files of 0, 1, 500, 1023, 1024, 5000, 99999, 1048576, 5000000 and 1073741824 bytes): `--color-scale=size` (gradient, the default mode) gives 24-bit escapes relative to the listing's range: bytes and k ESC[38;2;0;104;0m (k bold: ESC[1;38;2;0;104;0m), M ESC[38;2;86;78;0m, G ESC[38;2;255;173;146m. `--color-scale=size --color-scale-mode=fixed` gives the number ESC[1;32m and the unit ESC[32m as separate escapes (ESC[1;32m1.0ESC[0mESC[32mkESC[0m; bytes ESC[1;32m0ESC[0m). Work out the gradient's formula from enough measured points (vary the range and EZA_MIN_LUMINANCE) and from eza_colors(5); record it in an ADR.

## Acceptance criteria

- [x] --color-scale (all, age, size) and --color-scale-mode (fixed, gradient) give the measured escapes, pinned by unit tests.
- [x] EZA_MIN_LUMINANCE changes the gradient as eza 0.23.5 does, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Measured eza 0.23.5 on Windows (sizes 0..1000 step 100, 500..1000, the 0..1 GiB set, ages 1 s to 3650 days; every foreground 30-37, 90-97, 38;5;n, 38;2;r;g;b; EZA_MIN_LUMINANCE -100..100 and malformed values) and fitted the gradient: Oklab lightness `min + (1-min)·e^(-4(1-x))` over the foreground read as linear RGB, purple (0.5,0,0.5), hue-less colours grey; position `(v-min)/(max-min)`, 1 when all equal. Recorded in ADR-0068; every measured escape is pinned in OklabGradientTests, MinimumLuminanceTests and ColourScaleTests.
- Fixed mode measured to use 1;32 (number) and 32 (unit) unless a colour variable set the size key, so `ColourScheme` gained `SetsKey`. touches widened to ColourScheme.cs and ColourSchemeTests.cs for that: no task in Doing on origin/work/dark-factory names any eza file.
- Choice: `ColourScale` takes fields, mode, luminance and the ColourScheme as plain parameters and the caller passes each cell's range (as the task says); parsing --color-scale's raw values into `ColourScaleFields` is left to the command that wires the long view, since `--color-scale` with no value printed nothing to measure here.
- Criteria about CI on other platforms: the code is pure arithmetic and string work, no file system or OS behaviour.
- Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary: 100% line, 100% branch, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 1c52460d 66da6775 4ecbba08.
- 2026-12-17: Doing -> Done. Snip.Eza.Render colours size and date cells for --color-scale and --color-scale-mode, with EZA_MIN_LUMINANCE, as eza 0.23.5 does

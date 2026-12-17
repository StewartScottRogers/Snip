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
completed: 2026-12-17
---
# BL-126 — Port eza's LS_COLORS and EZA_COLORS colour schemes (eza_colors(5) keys and globs) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Colours/Environment overlays LS_COLORS and EZA_COLORS (eza_colors(5): two-letter keys, `*.ext` and other globs, `reset`) on BL-125's default theme, giving the escapes eza 0.23.5 gives.

## Context

Split from BL-120 (second of three: BL-125 theme, BL-126 LS_COLORS/EZA_COLORS, BL-127 --color-scale). eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Take the variables' values as plain parameters (no reference to Snip.Eza.Options). Measured in Eza.md: `EZA_COLORS='*.txt=31'` prints ESC[31ma.txt. Measure precedence (EZA_COLORS over LS_COLORS, globs over kinds and classes), `reset`, malformed entries and every key eza_colors(5) lists through the pinned binary.

## Acceptance criteria

- [x] LS_COLORS and EZA_COLORS change the theme as eza 0.23.5 does (every eza_colors(5) key, globs, `reset`, precedence, malformed entries), with unit tests pinning the measured escapes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Delivered in `Snip.Eza.Render.UnitLibrary/Colours/Environment`: `SgrValueParser` (entry values), `NameGlob` (glob keys), `ColourScheme.Create(lsColors, ezaColors, exaColors)` (theme overlay plus globs, `FileNameStyle`). Decisions in ADR-0061.
- Measured with the pinned eza 0.23.5 Windows binary (`--color=always -1`, `-l`): LS_COLORS knows only di ex fi pi so bd cd ln or (anything else, `ur` included, is a glob); EZA_COLORS knows every eza_colors(5) key except `ic`, `sn`/`sb` set all five size keys; LS_COLORS applies first, EZA_COLORS after; the last matching glob wins; globs beat file classes and `fi` but not directories; globs are case-sensitive, name-only, Rust-glob syntax, an invalid one drops its entry; `di=` / `di` / `di=31=32` are ignored, `di=xyz` is plain; EXA_COLORS is read only when EZA_COLORS is unset.
- `reset` (exact first entry of EZA_COLORS/EXA_COLORS) does not blank the theme as eza_colors(5) says: it switches off file-class colouring only; di, hd, da, xx and size keys keep their defaults (pinned in ColourSchemeTests).
- Not measurable on Windows: executable versus glob (Windows eza marks nothing executable); decided `ex` wins, like directories, and recorded in ADR-0061 for a Linux re-measure.
- Wiring `ColourScheme` into the renderers and reading the variables from the environment is left to the tasks that render names (not in this task's touches).
- Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Snip.Eza.Render.UnitTests 349 passed (new tests included); full fast run green; platform-neutral (pure string tests, no file system).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7d63c576 4ecbba08.
- 2026-12-17: Doing -> Done. LS_COLORS, EZA_COLORS and EXA_COLORS overlay eza's theme with keys, name globs and reset as eza 0.23.5 does

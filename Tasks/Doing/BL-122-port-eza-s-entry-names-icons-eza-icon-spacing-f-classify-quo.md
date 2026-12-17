---
id: BL-122
title: Port eza's entry names (--icons, EZA_ICON_SPACING, -F/--classify, quoting, --no-quotes, --hyperlink, --absolute) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092, BL-125, BL-126]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitTests/Names]
requirement: none
created: 2026-12-17
completed:
---
# BL-122 — Port eza's entry names (--icons, EZA_ICON_SPACING, -F/--classify, quoting, --no-quotes, --hyperlink, --absolute) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Names renders one entry's name cell as eza 0.23.5 does: icon, classify mark, quoting, hyperlink and absolute path.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Split from BL-096; its sibling parts live in disjoint subfolders of Snip.Eza.Render.UnitLibrary (Colours BL-120, Grid BL-121, Names BL-122, Long BL-123) and BL-124 composes them. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options) so the parts build in parallel. Icon tables are measured from the binary, never copied from eza's repository. Uses BL-120's colour choice for the name and icon.

## Acceptance criteria

- [ ] --icons (always, auto, never) with EZA_ICON_SPACING, -F/--classify (always, auto, never), quoting of names with spaces and --no-quotes, --hyperlink and --absolute (on, follow, off) print as measured, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes


## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8c458d4e 4ecbba08.

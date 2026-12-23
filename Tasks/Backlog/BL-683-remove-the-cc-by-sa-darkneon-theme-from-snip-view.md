---
id: BL-683
title: Remove the CC BY-SA DarkNeon theme from snip view
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary, Original/Bat/Snip.Bat.Themes.UnitTests, THIRD-PARTY-NOTICES.txt, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-23
completed:
---
# BL-683 — Remove the CC BY-SA DarkNeon theme from snip view

## Goal

Snip ships no CC BY-SA 3.0 theme: DarkNeon is gone from `snip view`, and asking for it behaves as asking for any theme that does not exist.

## Context

DarkNeon is the one bundled bat theme under a share-alike licence (`Bat.md`, ADR-0048, BL-614). Stewart decided on 2026-12-23 to remove it (BL-642). Remove the theme's data, its entry in `Acknowledgements.txt` and its notice; `--list-themes` then has one theme fewer than bat's, which is a chosen difference from ADR-0002. Check for the theme in every form it may be embedded in (compiled, compressed or generated), in the script that builds the assets, so that a rebuild does not bring it back, and in the build output of the packages.

## Acceptance criteria

- [ ] No file in the repository or in a published `snip` holds the theme's data; the asset build leaves it out, and a unit test pins that.
- [ ] `snip view --theme=DarkNeon` and `BAT_THEME=DarkNeon` warn and fall back as for an unknown theme, and `--list-themes` leaves it out, pinned by unit tests.
- [ ] An ADR, `Bat.md` and `KnownDifferences.txt` record the difference, and `THIRD-PARTY-NOTICES.txt` and `Acknowledgements.txt` no longer list the theme.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.

---
id: BL-165
title: Render eza's symbolic link targets (name -> target, broken links, -F on the target) in Snip.Eza.Render.Names
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-122]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Names/Links, Original/Eza/Snip.Eza.Render.UnitTests/Names/Links]
requirement: none
created: 2026-12-17
completed:
---
# BL-165 — Render eza's symbolic link targets (name -> target, broken links, -F on the target) in Snip.Eza.Render.Names

## Goal

Snip.Eza.Render.UnitLibrary/Names/Links renders a symbolic link's name cell with its target as eza 0.23.5 does in the one-line and long views.

## Context

Found by BL-122 (ADR-0071). eza is EUPL-1.2: measure the pinned binary only, never read its source. Measured on Windows with eza 0.23.5: `eza -1 link.txt` prints `link.txt -> a.txt`; with `--color=always` `ESC[36mlink.txt ESC[0m ESC[1;90m->ESC[0m a.txt`; a link to a directory prints the target's parent path in cyan then the target's name in its own colour (`'C:\...\bl122'\ESC[1;34msub`); a broken link's arrow is `ESC[31m->` and its target `ESC[4;31m`; with `-F=always` the target, not the link, gets the mark (`... \sub/`), while the grid (no arrow) marks the link `@`. Build on `NameCell`, `NameQuoting`, `ClassifyMark` and `FileIcon` in Names/ (BL-122); take settings as plain parameters.

## Acceptance criteria

- [ ] A symbolic link's name cell with its target (plain, coloured, broken, to a directory, with -F and icons) prints as measured on eza 0.23.5, pinned by unit tests in Snip.Eza.Render.UnitTests/Names/Links.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: acdca769 4ecbba08.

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
completed: 2026-12-18
---
# BL-165 — Render eza's symbolic link targets (name -> target, broken links, -F on the target) in Snip.Eza.Render.Names

## Goal

Snip.Eza.Render.UnitLibrary/Names/Links renders a symbolic link's name cell with its target as eza 0.23.5 does in the one-line and long views.

## Context

Found by BL-122 (ADR-0071). eza is EUPL-1.2: measure the pinned binary only, never read its source. Measured on Windows with eza 0.23.5: `eza -1 link.txt` prints `link.txt -> a.txt`; with `--color=always` `ESC[36mlink.txt ESC[0m ESC[1;90m->ESC[0m a.txt`; a link to a directory prints the target's parent path in cyan then the target's name in its own colour (`'C:\...\bl122'\ESC[1;34msub`); a broken link's arrow is `ESC[31m->` and its target `ESC[4;31m`; with `-F=always` the target, not the link, gets the mark (`... \sub/`), while the grid (no arrow) marks the link `@`. Build on `NameCell`, `NameQuoting`, `ClassifyMark` and `FileIcon` in Names/ (BL-122); take settings as plain parameters.

## Acceptance criteria

- [x] A symbolic link's name cell with its target (plain, coloured, broken, to a directory, with -F and icons) prints as measured on eza 0.23.5, pinned by unit tests in Snip.Eza.Render.UnitTests/Names/Links.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Measured eza 0.23.5 on Windows x64 and on the Linux x86_64 release under WSL (fixture script `bl165-linux*.sh`), with `--color=always` and `EZA_COLORS` overrides naming `xx` (arrow), `or` (broken arrow), `lp` (target directory) and `or`+`bO` (broken target). Recorded in ADR-0157 (a new ADR file and one README row, outside `touches` but overlapping no task).
- Added `Names/Links/`: `LinkNameCell` (the cell), `LinkTarget`, `LinkStyles` (from the theme), `LinkTargetPath` and `LinkTargetParts` (Rust-like split of the stored target: `sub//./s2///in.txt` prints `sub//./s2/` + `in.txt`, `/home` one separator, `C:\Windows` two), `LinkPathFlavour` (Unix or Windows rules, so both platforms' answers are pinned without OS conditions).
- Not wired into the one-line and long layouts yet: the caller (`EntryListRenderer`/`EzaCommand`, with the link reading in Snip.Eza.Metadata) still has to pass a `LinkTarget`. Seen while measuring: the grid paints a broken link's own name in `or`, not `ln`.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: acdca769 4ecbba08.
- 2026-12-18: Doing -> Done. LinkNameCell renders link -> target (plain, coloured, broken, directory, -F, icons) as eza 0.23.5 measured on Linux and Windows

---
id: BL-590
title: Paint a link's kind in snip list -l as eza does on Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering, Original/Eza/Snip.Eza.Render.UnitTests/Rendering, Original/Eza/Snip.Eza.Render.UnitLibrary/Colours/Theme/EzaTheme.cs, Documentation/Planning/Decisions/ADR-0333-snip-list-paints-a-windows-links-kind-as-a-pipe-and-the-archive-letter-as-a-file.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-590 — Paint a link's kind in snip list -l as eza does on Windows

## Goal

`snip list -l` paints the kind of a symbolic link or junction in the mode column as eza does on Windows.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289 and measured again in BL-290.
On Windows eza paints the `l` of a symbolic link or junction in the mode column yellow (`ESC[33ml`), and snip cyan (`ESC[36ml`).

## Acceptance criteria

- [x] A Windows link's mode cell is pinned to eza's bytes.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

BL-290 did the running user's and groups' cells, so that part was cut from this task.

Measured on Windows (ADR-0333): the `l` is painted with the key `pi`, for file and directory links, junctions and broken ones,
and `ln` never changes it; the `a` of a mode cell is `fi`, which snip left uncoloured. Both are fixed in `PermissionsCell`.
`touches` was widened to `EzaTheme.cs`, only for two comments that said a kind's key always paints the mode column, and to the ADR.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6b82a23c 31b25e62.
- 2026-12-23: Doing -> Done. snip list -l paints the mode cell of a Windows link or junction with eza's bytes, whatever LS_COLORS and EZA_COLORS set

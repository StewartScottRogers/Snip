---
id: BL-590
title: Paint your own user and groups in snip list -l as eza does on Unix, and a link's kind on Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-590 — Paint your own user and groups in snip list -l as eza does on Unix, and a link's kind on Windows

## Goal

`snip list -l` paints the user running it `uu` and their groups `gu` on Unix, and the kind of a symbolic link as eza does on Windows.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289: Snip.Eza.Render takes RenderSettings.CurrentUserId and CurrentGroupIds, but snip list never sets them, so your own files are painted `un`/`gn`, or `uR`/`gR` for root. eza run as root paints root `uu` and group root `gu` (Linux). A seam in EzaHost has to give the effective user ID and the user's groups.
On Windows eza paints the `l` of a symbolic link or junction in the mode column yellow (`ESC[33ml`), and snip cyan (`ESC[36ml`).

## Acceptance criteria

- [ ] The user and group cells of your own, root's and another user's entries are pinned by unit tests of snip list.
- [ ] A Windows link's mode cell is pinned to eza's bytes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

Overlap: BL-290 also covers the running user's cells. Whichever runs first does them, and the other drops that part.

## Log

- 2026-12-22: Created.

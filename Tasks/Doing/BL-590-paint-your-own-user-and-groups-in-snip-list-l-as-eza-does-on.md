---
id: BL-590
title: Paint a link's kind in snip list -l as eza does on Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Rendering, Original/Eza/Snip.Eza.Render.UnitTests/Rendering]
requirement: none
created: 2026-12-22
completed:
---
# BL-590 — Paint a link's kind in snip list -l as eza does on Windows

## Goal

`snip list -l` paints the kind of a symbolic link or junction in the mode column as eza does on Windows.

## Context

eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. Found in BL-289 and measured again in BL-290.
On Windows eza paints the `l` of a symbolic link or junction in the mode column yellow (`ESC[33ml`), and snip cyan (`ESC[36ml`).

## Acceptance criteria

- [ ] A Windows link's mode cell is pinned to eza's bytes.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

BL-290 did the running user's and groups' cells, so that part was cut from this task.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6b82a23c 31b25e62.

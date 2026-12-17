---
id: BL-010
title: Wire snip find: FdCommand composes the fd parts
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-039, BL-040, BL-005, BL-006, BL-007, BL-008, BL-028]
touches: [Snip.Fd.UnitLibrary, Snip.Fd.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-010 — Wire snip find: FdCommand composes the fd parts

## Goal

`snip find` runs for real: options, walk, filters and output wired together, replacing NotYetPorted.

## Context

Snip.Fd.UnitLibrary is wiring only (CLAUDE.md, ports). Depends on the shared layers and every fd part.

## Acceptance criteria

- [x] `snip find -e cs` in this repository lists the .cs files fd 10.5.2 lists, in the same order with its sorting option.
- [x] FdCommand no longer calls NotYetPorted; Snip.Fd.UnitTests cover the wiring.
- [x] FdCommand returns IsPorted true, and an AiHelp that lists the options `snip find` takes and its exit codes.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 504ca74b 0c1b7d29 a3fd7f22 c73dfc7b.
- 2026-12-17: Doing -> Done. snip find runs for real: fd's options, the walk, filters and output wired, matching fd 10.5.2

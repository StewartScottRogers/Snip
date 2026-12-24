---
id: BL-917
title: List a folder whose name ends in a space on Windows as eza does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs, Original/Eza/Snip.Eza.Tree.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Listing, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-917 — List a folder whose name ends in a space on Windows as eza does

## Goal

`snip list` on Windows lists the files of a folder whose name ends in a space, as the pinned eza does.

## Context

Measured in BL-904 by running the pinned eza on Windows. The fixture has, made by `\\?\` paths: `a` (empty, 2001) beside `a.` (4 bytes, 2010), `b` (4 bytes, 2010) beside `b␠` (empty, 2001), and folders `e` (holds `one`) beside `e␠` (holds `two`). `␠` stands for a space at the end of a name.

| Arguments | eza | snip list |
|---|---|---|
| `d. e␠` | `two` under `'e ':` | `one` |
| `-l --no-time e␠` | `-a--- 2 two` | `-a--- 1 one` |
| `-lR --no-time .`, `-T .`, `-lT --total-size .` | `two` under `e␠` | `one` |
| `--absolute=on -1 e␠` | `…\e␠\two` | `…\e␠\one` |

The sizes and times of `a.` and `b␠` are the neighbour's in both, and so are the files of a folder named `d.`: keep that. `FileSystemDirectorySource` takes `Path.GetFullPath` of the folder, which drops the space.

## Acceptance criteria

- [x] BL-916 holds this task's work and criteria.

## Notes

Merged into BL-916 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- A differential test on Windows compares each row above with the pinned eza.
- A unit test in the changed library covers a folder whose name ends in a space.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: be7f32c1.
- 2026-12-24: Doing -> Done. Not built: merged into BL-916 (ADR-0395, BL-928).

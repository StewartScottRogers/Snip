---
id: BL-907
title: Search a folder whose name ends in a space on Windows as rg does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting, Original/Ripgrep/Snip.Ripgrep.UnitTests, Shared/Walk/Snip.Walk.UnitLibrary, Shared/Walk/Snip.Walk.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-907 — Search a folder whose name ends in a space on Windows as rg does

## Goal

`snip search` on Windows searches the files of a folder whose name ends in a space, as the pinned rg does.

## Context

Measured in BL-904 with the pinned rg on Windows. The fixture has, made by `\\?\` paths: `a` (empty, 2001) beside `a.` (4 bytes, 2010), `b` (4 bytes, 2010) beside `b␠` (empty, 2001), and folders `e` (holds `one`) beside `e␠` (holds `two`). `␠` stands for a space at the end of a name.

| Arguments | rg | snip search |
|---|---|---|
| `--sort path . .` | ends in `.\e␠\two:22`, exit 0 | `rg: .\e␠\one: The system cannot find the file specified. (os error 2)`, exit 2 |
| `. e␠` | `e␠\two:22` | `e␠\one:1` |
| `--files e␠` | `e␠\two` | `e␠\one` |
| `--files --max-filesize 1 .` | `a`, `b␠`, `d\one`, `d.\one`, `e\one` | `a`, `a.`, `d\one`, `d.\one`, `e\one`, `e␠\one` |

Reading a file named on the command line is the same in both: `a.` reads `a`, and a folder `d.` reads `d`. Match that too. The walk asks `DiskWalkFileSystem.List` for `e␠` and .NET opens `e`; BL-906 needs the same change in `Snip.Walk`, so do that one first.

## Acceptance criteria

- [ ] A differential test on Windows compares each row above with the pinned rg.
- [ ] A unit test in the changed library covers a folder whose name ends in a space.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.

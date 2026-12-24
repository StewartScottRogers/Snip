---
id: BL-904
title: Tell a file whose name ends in a dot or space from its neighbour in snip duplicates on Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Duff/Snip.Duff.UnitLibrary/DiskDuffFileSystem.cs, Original/Duff/Snip.Duff.UnitTests/DiskDuffFileSystemTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-904 — Tell a file whose name ends in a dot or space from its neighbour in snip duplicates on Windows

## Goal

`snip duplicates` on Windows never reads one file in place of another whose name differs only by dots or spaces at its end.

## Context

Measured in BL-886: a folder holds `a` and `a.` (made with a `\\?\` path, as WSL and Git can) with different text. `snip duplicates -r` on the folder, and `snip find | snip duplicates`, report `a` and `a.` as duplicates of each other, because Windows drops the dot and both names open `a`. With `-e` a script would then delete a file that has no copy. duff has no Windows build; on Linux it reads both files.

`DiskDuffFileSystem` opens names as given. A path that starts with `\\?\` is taken as it is written. A name typed by a user, such as `a.csv.` for `a.csv`, works today and may keep working only when no file has that exact name.

## Acceptance criteria

- [ ] A unit test on Windows makes `a` and `a.` with different text and finds no cluster with `-r` and with both names given; one with the same text finds both.
- [ ] The same holds for a name that ends in a space.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Duff.UnitLibrary.

## Notes

- 2026-12-24: raised to High, because a wrong cluster can lead somebody to delete a file that has no copy.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 065422de c21eee46 ff8c0f68.

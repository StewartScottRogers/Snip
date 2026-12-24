---
id: BL-915
title: Read each file by its exact name in snip find on Windows as fd does
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdEntryInspector.cs, Original/Fd/Snip.Fd.UnitTests, Shared/Walk/Snip.Walk.UnitLibrary, Shared/Walk/Snip.Walk.UnitTests]
requirement: none
created: 2026-12-24
completed:
---
# BL-915 — Read each file by its exact name in snip find on Windows as fd does

## Goal

`snip find` on Windows filters and lists the same files as the pinned fd when names differ only by a dot or space at their end.

## Context

Measured in BL-904 with the pinned fd on Windows. The fixture has, made by `\\?\` paths: `a` (empty, 2001) beside `a.` (4 bytes, 2010), `b` (4 bytes, 2010) beside `b␠` (empty, 2001), and folders `e` (holds `one`) beside `e␠` (holds `two`). `␠` stands for a space at the end of a name.

| Arguments | fd | snip find |
|---|---|---|
| `-t e .` | `a`, `b␠` | `a`, `a.` |
| `--changed-before 2005-01-01` | `a`, `b␠`, `d\one`, `d.\one`, `e\one` | `a`, `a.`, `d\one`, `d.\one`, `e\one`, `e␠\one` |
| `"" e␠` | `e␠\two` | `e␠\one` |
| `-L .` | lists `e␠\two` | lists `e␠\one` |

High, because these filters choose files to delete: `snip find -t e` names `a.`, which is not empty. fd takes size and time from the directory listing; `FdEntryInspector` opens the name, and `DiskWalkFileSystem.List` opens `e` for `e␠`, because .NET drops the dots and spaces that Win32 drops. fd itself reads `d` for a folder named `d.`; match that. `WindowsExactPath` in `Snip.Duff` (ADR-0382) shows how to open an exact name. BL-916 needs the same change in `Snip.Walk`.

Also measured: `-a "" e␠` printed `…\t\e\one` in fd and `…\t\e␠\one` in `snip find`.

## Acceptance criteria

- [ ] A differential test on Windows compares each row above, and `-a`, with the pinned fd.
- [ ] A unit test in the changed library covers a file and a folder whose name ends in a space, and a file whose name ends in a dot.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 237dfc70 6184edda 8374a2f7.
- 2026-12-24: Doing -> Backlog. The computer is rebooted: nothing was written yet, so it starts afresh in the next shift
- 2026-12-24: Backlog -> Doing. Criteria at claim: 237dfc70 6184edda 8374a2f7.

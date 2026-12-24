---
id: BL-915
title: Read each file by its exact name in snip find on Windows as fd does
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Shared/Walk/Snip.Walk.UnitLibrary, Shared/Walk/Snip.Walk.UnitTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdExactNameDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0397-snip-find-opens-each-walked-entry-by-the-name-its-folder-lists-on-windows.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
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

- [x] A differential test on Windows compares each row above, and `-a`, with the pinned fd.
- [x] A unit test in the changed library covers a file and a folder whose name ends in a space, and a file whose name ends in a dot.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- 2026-12-24: `ListedPath` in `Snip.Walk` holds the path rules (ADR-0397). It is in `Shared` because ripgrep needs the same (BL-916) and a port may not use another's `WindowsExactPath`, whose rules are duff's.
- 2026-12-24: for BL-916: pass `new DiskWalkFileSystem(listsAsRust: true)` and read lengths by `ListedPath.OfEntry`; a file named on the command line keeps its plain path. The default lists by the plain name, because the pinned fzf does: `e␠` lists `e` there, and `snip fuzzy` already matches it.
- 2026-12-24: also found and fixed in the same code: a link whose name ends in a dot was taken for a file; `-L` judged a link to `a.` by `a`; a root `e␠` read the ignore file of `e`; a followed link `gone.` to nothing was listed where fd reports an error; `-a` listed nothing for a `\\server\share` or `\\?\` path.
- 2026-12-24: `touches` widened to the rest of `Snip.Fd.UnitLibrary`, the differential test and the ADR; no other task in Doing names them.
- 2026-12-24: left as it is: fd refuses a search path that is a bare device name (`CON`), `snip find` walks a folder of that name. `-t x` on Windows is BL-786.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 237dfc70 6184edda 8374a2f7.
- 2026-12-24: Doing -> Backlog. The computer is rebooted: nothing was written yet, so it starts afresh in the next shift
- 2026-12-24: Backlog -> Doing. Criteria at claim: 237dfc70 6184edda 8374a2f7.
- 2026-12-24: Doing -> Done. snip find on Windows lists, filters and follows the same files as fd when names differ only by a dot or a space at their end.

---
id: BL-921
title: Keep an 8.3 short path in snip find -a and -x on Windows as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-921 — Keep an 8.3 short path in snip find -a and -x on Windows as fd does

## Goal

On Windows `snip find -a` prints, and `-a -x` passes on, the working directory's path with its 8.3 short names, as fd 10.5.2 does.

## Context

Measured for BL-888. The working directory is `SHORT\REPOFO~1\INNERF~1`, whose long path is `LONG\repo folder\inner folder`:

| Command | fd 10.5.2 | snip |
|---|---|---|
| `-a`, `-a .` | `SHORT\REPOFO~1\INNERF~1\keep long.txt` | `LONG\repo folder\inner folder\keep long.txt` |
| `-a -x cmd /c echo` | the short path | the long path |
| in `SHORT`: `-a keep REPOFO~1` | `SHORT\REPOFO~1\inner folder\keep long.txt` | `LONG\REPOFO~1\inner folder\keep long.txt` |

A short name in the search path itself is kept already. The working directory comes from `Environment.CurrentDirectory` in `FdCommand`. .NET gives the long name in `Path.GetFullPath`, `Environment.CurrentDirectory` and `FullName`; `GetFullPathNameW` keeps the short one (ADR-0389, `Snip.Gdu.Scanner`'s `Windows/WindowsFullPath`). Ports never reference each other: the first of BL-921 to BL-925 to need that call moves it to `Shared/`, as a task of its own if other lanes are in the way.
`-p`, `--hyperlink`, `--base-directory` and `--search-path` were not ported then: fd shows and matches the short path with each.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: both paths lead to the same file, and only a directory given by its 8.3 name shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test on Windows compares the three rows above with fd; it ends Inconclusive where the disk makes no short names.
- Ignore files above the working directory still apply when it is given by its short path, checked by a test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): both paths lead to the same file, and only a directory given by its 8.3 name shows it.

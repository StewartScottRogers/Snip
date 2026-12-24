---
id: BL-922
title: Keep an 8.3 short path in snip list --absolute on Windows as eza does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListedEntries.cs, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-922 — Keep an 8.3 short path in snip list --absolute on Windows as eza does

## Goal

On Windows `snip list --absolute=on` prints a path with its 8.3 short names, as eza 0.23.5 does.

## Context

Measured for BL-888. `SHORT\REPOFO~1\INNERF~1` is the short path of `LONG\repo folder\inner folder`:

| Command | eza 0.23.5 | snip |
|---|---|---|
| `--absolute=on SHORT\REPOFO~1\INNERF~1`, or `.` in that directory | `SHORT\REPOFO~1\INNERF~1\skip.txt` | `LONG\repo folder\inner folder\skip.txt` |
| in `LONG\repo folder`: `--absolute=on INNERF~1` | `LONG\repo folder\INNERF~1\skip.txt` | `LONG\repo folder\inner folder\skip.txt` |
| in the short directory: `-d --absolute=on .` | the short path | the long path |

`--absolute=follow`, `--hyperlink=always`, `--git-ignore`, `--git`, `--git-repos` and `-R` agree already: the first two give the long path in both.
`EzaListedEntries` makes the path. .NET gives the long name in `Path.GetFullPath`, `Environment.CurrentDirectory` and `FullName`; `GetFullPathNameW` keeps the short one (ADR-0389, `Snip.Gdu.Scanner`'s `Windows/WindowsFullPath`). Ports never reference each other: the first of BL-921 to BL-925 to need that call moves it to `Shared/`, as a task of its own if other lanes are in the way.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: both paths lead to the same file, and only a directory given by its 8.3 name shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test on Windows compares the three rows above, `--absolute=follow` and `--hyperlink=always` with eza; it ends Inconclusive where the disk makes no short names.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): both paths lead to the same file, and only a directory given by its 8.3 name shows it.

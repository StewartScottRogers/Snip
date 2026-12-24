---
id: BL-924
title: Match --map-syntax of snip view with a path's 8.3 short name too on Windows as bat does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatPrinterFactory.cs, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-924 — Match --map-syntax of snip view with a path's 8.3 short name too on Windows as bat does

## Goal

On Windows `--map-syntax` of `snip view` matches a file given by an 8.3 short path as bat 0.27.0's does.

## Context

Measured for BL-888 in the long path of a directory that holds `inner folder`, whose short name is `INNERF~1`, for `INNERF~1\some data.xyz`:

| Option | bat 0.27.0 | snip |
|---|---|---|
| `--map-syntax '**/INNERF~1/*:JSON'` | highlights as JSON | plain text |
| `--map-syntax '**/inner folder/*:JSON'` | highlights as JSON | the same |

When the working directory has the short name and the argument is only `some data.xyz`, both match the long name alone. So bat matches more than one
form of the path: measure which. `BatPrinterFactory.SelectSyntax` makes the path. .NET gives the long name in `Path.GetFullPath`, `Environment.CurrentDirectory` and `FullName`; `GetFullPathNameW` keeps the short one (ADR-0389, `Snip.Gdu.Scanner`'s `Windows/WindowsFullPath`). Ports never reference each other: the first of BL-921 to BL-925 to need that call moves it to `Shared/`, as a task of its own if other lanes are in the way.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a syntax mapping written for an 8.3 name shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test on Windows compares both rows and the last case with bat; it ends Inconclusive where the disk makes no short names.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a syntax mapping written for an 8.3 name shows it.

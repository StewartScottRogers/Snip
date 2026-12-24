---
id: BL-923
title: Keep an 8.3 short path in snip search's hyperlinks on Windows as ripgrep does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard/HyperlinkTarget.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepPrinterColours.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-923 — Keep an 8.3 short path in snip search's hyperlinks on Windows as ripgrep does

## Goal

On Windows the hyperlinks of `snip search` hold a path with its 8.3 short names, as ripgrep 16.0.0's do.

## Context

Measured for BL-888 with `-l --color=always --hyperlink-format=file://{path} needle` and the path `SHORT\REPOFO~1\INNERF~1`, `.` in that directory, or
`INNERF~1` in the one above: rg's link has `REPOFO~1/INNERF~1/keep%20long.txt`, snip's `repo%20folder/inner%20folder/keep%20long.txt`. The file names
printed, and `--files`, agree. Both links lead to the same file. `HyperlinkTarget` makes the path. .NET gives the long name in `Path.GetFullPath`, `Environment.CurrentDirectory` and `FullName`; `GetFullPathNameW` keeps the short one (ADR-0389, `Snip.Gdu.Scanner`'s `Windows/WindowsFullPath`). Ports never reference each other: the first of BL-921 to BL-925 to need that call moves it to `Shared/`, as a task of its own if other lanes are in the way.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: both paths lead to the same file, and only a directory given by its 8.3 name shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test on Windows compares the three paths above with rg; it ends Inconclusive where the disk makes no short names.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): both paths lead to the same file, and only a directory given by its 8.3 name shows it.

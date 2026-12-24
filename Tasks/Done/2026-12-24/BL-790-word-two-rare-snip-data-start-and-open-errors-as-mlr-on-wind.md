---
id: BL-790
title: Word two rare snip data start and open errors as mlr on Windows does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-702]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitTests/MillerDiskFilesTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-790 — Word two rare snip data start and open errors as mlr on Windows does

## Goal

Two error texts of `snip data` are mlr 6.24.0's on Windows.

## Context

Measured in BL-702 on Windows:

- `cat p\` (a file name with a separator after it): mlr writes `mlr: open p\: The directory name is invalid.`; snip adds .NET's ` : '<full path>'.` after it.
- `COMSPEC=C:\nosuch\cmd.exe` and `put 'end{print | "sort", 1}'`: mlr writes `mlr: could not launch command "sort" for pipe-to: fork/exec C:\nosuch\cmd.exe: The system cannot find the path specified.`; snip gives .NET's `An error occurred trying to start process ...`. `StartShell` words it right for `--prepipe`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the words of two errors differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Both commands give mlr's stderr and exit code, compared by a differential test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every changed library.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the words of two errors differ.

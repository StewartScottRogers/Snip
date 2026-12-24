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
completed:
---
# BL-790 — Word two rare snip data start and open errors as mlr on Windows does

## Goal

Two error texts of `snip data` are mlr 6.24.0's on Windows.

## Context

Measured in BL-702 on Windows:

- `cat p\` (a file name with a separator after it): mlr writes `mlr: open p\: The directory name is invalid.`; snip adds .NET's ` : '<full path>'.` after it.
- `COMSPEC=C:\nosuch\cmd.exe` and `put 'end{print | "sort", 1}'`: mlr writes `mlr: could not launch command "sort" for pipe-to: fork/exec C:\nosuch\cmd.exe: The system cannot find the path specified.`; snip gives .NET's `An error occurred trying to start process ...`. `StartShell` words it right for `--prepipe`.

## Acceptance criteria

- [ ] Both commands give mlr's stderr and exit code, compared by a differential test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every changed library.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.

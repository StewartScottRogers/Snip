---
id: BL-716
title: Start a program named without a directory only from PATH in every port
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Exec.UnitLibrary/ProcessCommandLauncher.cs, Original/Bat/Snip.Bat.UnitLibrary/Pager/SystemPagerProcesses.cs, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Running/SystemProcessRunner.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes/SystemChildProcesses.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-716 — Start a program named without a directory only from PATH in every port

## Goal

A program that `snip find -x`, `snip view`'s pager, `snip fuzzy`'s commands or `snip disk`'s shell names without a directory never comes from the current directory where the upstream would not run it.

## Context

Found in BL-691 by reading, not measured for these ports. `Process.Start` looks for a bare name in the program's own directory and the current directory before `PATH` (`CreateProcess` on Windows, .NET's own search elsewhere). So a file named like a common tool, in a folder a person only searches, could run. `snip data`'s `exec` was the same until ADR-0282; `MillerProgramSearch` is the pattern. Look at `ProcessCommandLauncher` (fd), `SystemPagerProcesses` (bat), `SystemProcessRunner` (fzf) and `SystemChildProcesses` (gdu); some may search `PATH` themselves already. ripgrep's `ExecutableResolver` does. Measure each pinned upstream with such a file in the current directory first. If more than one port needs the change, file one task per port, or one for a shared search in `Shared/` (ADR-0004).

## Acceptance criteria

- [ ] Notes record, for fd, bat, fzf and gdu, what the pinned upstream and snip each run when the current directory holds a program of the name.
- [ ] Each difference is fixed with a unit test, or has a task of its own.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 80bcf514 480d2111.

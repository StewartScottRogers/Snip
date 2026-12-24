---
id: BL-868
title: Find why snip data takes over 45 seconds in the prepipe stop tests on Windows
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-868 — Find why snip data takes over 45 seconds in the prepipe stop tests on Windows

## Goal

`Run_CommandThatDoesNotEndByItself_IsStopped` passes on Windows for a reason that is understood, and fails only when snip does not stop a command.

## Context

In Integration run 51571478506 (73a6a00a, Windows) two of its five rows broke their limit of 45 seconds: `fills standard error` took 55 s, and `never reads its input`, whose command is only `echo a=1`, took 50 s. The exit code and the output were right. The merge of 73a6a00a waits for the answer.

Measured afterwards on another Windows computer at the same commit: in the first run after a build all five rows took 43 to 45 s, whatever their command, and one failed. In the next two runs they took 1 to 11 s. The whole test project took 5, 14, 10, 51 and 74 s on Windows in the last five candidates (92a6ff52, 4fc2add4, d6e282d9, 0cc584d7, 73a6a00a), and 0cc584d7 does not hold BL-789 (2548316b), which rewrote how commands are started. So a slow first start of a fresh build is likely, and a fault of BL-789 is not ruled out. Copying the built folder and starting that copy took only 1 to 4 s, five at once included, so the cause of the 43 s is not found.

## Acceptance criteria

- [ ] Notes say where the time goes (before snip's own code runs, in the read, in stopping the command, or in waiting for its output to close), measured in a first run after a build and in later ones, at 0cc584d7 and at 73a6a00a.
- [ ] If snip or BL-789's change is the cause, it is fixed. If the start of a fresh program is, the test measures the stopping without that start.
- [ ] The limit is not raised, and a command that is really left running still fails the test, shown by a deliberate change.

## Notes
## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 167e6343 9b1430c3 cdfe19b2.

---
id: BL-914
title: Stop what sh of MSYS2 started when snip data stops a command on Windows
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/WindowsProcessJob.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCancelledCommandTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-914 — Stop what sh of MSYS2 started when snip data stops a command on Windows

## Goal

On Windows with `MSYSTEM` set, `snip data` leaves no program running when it stops a command: a cancelled run, or the end of a run that did not read all of a `--prepipe` command.

## Context

Found by BL-719 and recorded in ADR-0381. There `snip data` runs commands through MSYS2's `sh`. `Process.Kill(entireProcessTree: true)` stops `sh` but not what `sh` runs: MSYS2 starts a program through a process that then goes, so the program's parent no longer exists. Measured with `sleep 600`, which ran on for its ten minutes. A Windows job object holds such programs too. With `cmd` as the shell nothing is left.

## Acceptance criteria

- [x] An integration test with `MSYSTEM` set cancels a run that waits for `sh -c "sleep 600"`, and `sleep` has gone afterwards; it ends Inconclusive where there is no `sh`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened: the job object is a class of its own, and the decision is ADR-0513.
- The new tests end Inconclusive where the PATH has no `sh.exe` (a plain PowerShell), and run where it has one (Git Bash, or Git's `usr\bin` added).
  Without the fix, the `exec` test and the not-read `--prepipe` test failed: `sleep` still ran after two minutes.
- `sleep 613` stands for the criterion's `sleep 600`, so that no other test's sleep is taken for it.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 45fafb63 45a3a303.
- 2026-12-27: Doing -> Done. snip data now holds each Windows command in a job object and stops it, also what MSYS2's sh started (ADR-0513).

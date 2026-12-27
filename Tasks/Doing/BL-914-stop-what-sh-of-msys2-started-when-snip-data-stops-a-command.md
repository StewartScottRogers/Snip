---
id: BL-914
title: Stop what sh of MSYS2 started when snip data stops a command on Windows
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCancelledCommandTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-914 — Stop what sh of MSYS2 started when snip data stops a command on Windows

## Goal

On Windows with `MSYSTEM` set, `snip data` leaves no program running when it stops a command: a cancelled run, or the end of a run that did not read all of a `--prepipe` command.

## Context

Found by BL-719 and recorded in ADR-0381. There `snip data` runs commands through MSYS2's `sh`. `Process.Kill(entireProcessTree: true)` stops `sh` but not what `sh` runs: MSYS2 starts a program through a process that then goes, so the program's parent no longer exists. Measured with `sleep 600`, which ran on for its ten minutes. A Windows job object holds such programs too. With `cmd` as the shell nothing is left.

## Acceptance criteria

- [ ] An integration test with `MSYSTEM` set cancels a run that waits for `sh -c "sleep 600"`, and `sleep` has gone afterwards; it ends Inconclusive where there is no `sh`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 45fafb63 45a3a303.

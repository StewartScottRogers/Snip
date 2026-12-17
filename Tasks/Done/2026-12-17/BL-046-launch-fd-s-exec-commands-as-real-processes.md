---
id: BL-046
title: Launch fd's --exec commands as real processes
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-009]
touches: [Original/Fd/Snip.Fd.Exec.UnitLibrary/ProcessCommandLauncher.cs, Original/Fd/Snip.Fd.Exec.UnitLibrary/BatchCommandLineLimit.cs, Original/Fd/Snip.Fd.Exec.UnitLibrary/FdExecRunner.cs, Original/Fd/Snip.Fd.Exec.UnitTests/BatchCommandLineLimitTests.cs, Original/Fd/Snip.Fd.Exec.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-046 — Launch fd's --exec commands as real processes

## Goal

fd's `-x`/`-X` commands start as real child processes through a `ProcessCommandLauncher` that implements `IFdCommandLauncher`, and a batch is split by the platform's command-line length limit.

## Context

BL-009 built the exec rules behind the `IFdCommandLauncher` seam (ADR-0022): placeholders, templates, `FdExecRunner` and fd's exit rule, all unit tested with `RecordingCommandLauncher`. Left for this task: the real launcher (`System.Diagnostics.Process`), mapping a missing program to `FdCommandOutcome.ProgramNotFound()` and any other start failure to `FdCommandOutcome.LaunchFailed(<OS message>)`, fd's buffering of each job's output so parallel `-x` jobs do not interleave, and splitting an `-X` batch so no command line passes the OS limit (fd 10.5.2's `argmax` behaviour). Measure each against the pinned fd 10.5.2 before pinning output. The launcher needs a child process, so its tests go in a new `Snip.Fd.Exec.IntegrationTests` project (use the `new-project` skill), and the launcher class carries an `ExcludeFromCodeCoverage` justification naming that project, as `ChildProcessRunner` does (ADR-0008).

## Acceptance criteria

- [x] `ProcessCommandLauncher` starts a program with the expanded arguments, waits for it, and reports its exit code; a missing program reports `ProgramNotFound`, and fd's `[fd error]: Command not found: "<program>"` line appears through `FdExecRunner`.
- [x] Each `-x` job's stdout and stderr are written whole, not interleaved with another job's, as fd does.
- [x] An `-X` batch whose command line would pass the platform's limit is split into several runs, each under the limit (`BatchCommandLineLimit`, unit tested).
- [x] `Snip.Fd.Exec.IntegrationTests` runs the launcher on Windows, Linux and macOS with platform-neutral commands; Measure-CodeQuality.ps1 passes for `Snip.Fd.Exec.UnitLibrary`.

## Notes

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 8c8bd908 a32b7444 175905e8 4aa70085.
- 2026-12-17: Doing -> Done. fd -x/-X commands run as real processes through ProcessCommandLauncher; parallel -x output is written whole; -X batches split at fd's measured command-line limit

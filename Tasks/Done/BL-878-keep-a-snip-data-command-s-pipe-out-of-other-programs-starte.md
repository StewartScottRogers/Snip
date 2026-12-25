---
id: BL-878
title: Keep a snip data command's pipe out of other programs started at the same moment on Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerConcurrentCommandTests.cs, Documentation/Planning/Decisions/ADR-0453-snip-data-gives-a-command-its-streams-on-windows-without-making-them-inheritable-in-its-own-process.md]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-878 — Keep a snip data command's pipe out of other programs started at the same moment on Windows

## Goal

A command that `snip data` starts through `--prepipe`, `| command` or `tee -p` on Windows is waited for only until it ends itself, whatever else the same process starts at that moment.

## Context

Found in BL-868. `WindowsCommandStart` gives its program an explicit handle list, so that program gets nothing else. But it first makes inheritable copies of the three streams in snip's own process, and `Process.Start` elsewhere in the process lets its child inherit every inheritable handle. A child started in that short time holds the write end of the command's output, and snip reads until that child ends.

Measured on Windows at 73a6a00a: 60 runs of `--prepipe "echo a=2" cat` through `MillerCommand` in one process took 0.3 s at most. While another thread started 60 `ping -n 15` with `Process.Start`, one run in each of two repetitions took 14.2 and 14.3 s.

Only a process that starts programs from two threads is affected: a caller of the .NET API, or the tests. The `snip` program was not seen to do it. `MillerProcesses.RunProcess` (`system` and `exec` on Windows) uses `Process.Start` too, so it can be the one that takes the handle.

## Acceptance criteria

- [x] A test that runs commands while another thread uses `Process.Start` for a long-lived program fails before the change and passes after it.
- [x] The programs snip starts still get their three streams and no other handle.
- [x] What cannot be prevented when the caller itself uses `Process.Start` is written in the code's documentation.

## Notes

- Fixed in `WindowsCommandStart` alone (ADR-0453); `MillerProcesses` needed no change. The tests call it through a new parameter that runs an action just before the program starts, so `touches` has the project file (`InternalsVisibleTo`). They compare nothing with mlr, so the class is `MillerConcurrentCommandTests`.
- Before the change, with `ping -n 60` started at that moment: the output ended after 65 s, with the other program, and a write to a command that had gone did not fail. After it, both tests and the cancellation tests (8 in all) took 4 s.
- BL-945 (Backlog) describes the same cause for `tee -p`. This change removes it, but BL-945's own repeated test and measurement were not run.
- Not done, because the computer had to be rebooted: looking whether the program starts of the other ports (fd -x, fzf, rg --pre, bat's pager) leak handles in the same way.
- `Test-Affected.ps1` failed once under load: `Run_CommandWritesForEver_IsStoppedAsAFileIs` (json) in `MillerPrepipeTests` counts ten real seconds (BL-822) and uses a fake command. It passed alone and in the second whole run.

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 2c93235f f54948ae 1556a98c.
- 2026-12-25: Doing -> Done. A command of snip data on Windows is waited for only until it ends itself, whatever else the process starts at that moment

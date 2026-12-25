---
id: BL-878
title: Keep a snip data command's pipe out of other programs started at the same moment on Windows
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerConcurrentCommandDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-878 — Keep a snip data command's pipe out of other programs started at the same moment on Windows

## Goal

A command that `snip data` starts through `--prepipe`, `| command` or `tee -p` on Windows is waited for only until it ends itself, whatever else the same process starts at that moment.

## Context

Found in BL-868. `WindowsCommandStart` gives its program an explicit handle list, so that program gets nothing else. But it first makes inheritable copies of the three streams in snip's own process, and `Process.Start` elsewhere in the process lets its child inherit every inheritable handle. A child started in that short time holds the write end of the command's output, and snip reads until that child ends.

Measured on Windows at 73a6a00a: 60 runs of `--prepipe "echo a=2" cat` through `MillerCommand` in one process took 0.3 s at most. While another thread started 60 `ping -n 15` with `Process.Start`, one run in each of two repetitions took 14.2 and 14.3 s.

Only a process that starts programs from two threads is affected: a caller of the .NET API, or the tests. The `snip` program was not seen to do it. `MillerProcesses.RunProcess` (`system` and `exec` on Windows) uses `Process.Start` too, so it can be the one that takes the handle.

## Acceptance criteria

- [ ] A test that runs commands while another thread uses `Process.Start` for a long-lived program fails before the change and passes after it.
- [ ] The programs snip starts still get their three streams and no other handle.
- [ ] What cannot be prevented when the caller itself uses `Process.Start` is written in the code's documentation.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 2c93235f f54948ae 1556a98c.

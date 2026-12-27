---
id: BL-945
title: Keep another program started at the same moment from holding the pipe of a snip data command on Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-945 — Keep another program started at the same moment from holding the pipe of a snip data command on Windows

## Goal

In a .NET program that starts programs on several threads, a `snip data` run on Windows ends when its own command has gone, whatever else was started at the same moment.

## Context

Found by BL-939. `WindowsCommandStart` makes inheritable copies of the pipe ends for as long as `CreateProcess` takes. The command itself gets only its own handles, but a program that another thread starts in that time with `Process.Start` inherits every inheritable handle, so also the end the command reads from. `CommandInput` then closes snip's copy after a second (ADR-0359), the write still finds a reader, and the run waits until that other program ends.

Measured on Windows: `MillerCommand` run on 4 threads with `seqgen --start 1 --stop 3000 then tee -p "exit 0"`, beside a thread that started `ping -n 6 127.0.0.1` every 50 ms: 3 of 101 runs took 5.8 to 6.2 s instead of about 1 s. Without the other thread, 0 of 76 did.

The `snip` executable starts one program at a time and does not have this. The MCP server starts none. The lock `Process.Start` takes is .NET's own and cannot be shared, so programs started by the caller's own code may stay out of reach; those snip starts need not.

## Acceptance criteria

- [ ] Notes state which starts can still get a copy of the pipe, and why, with the measurement above run again.
- [ ] An Integration test on Windows runs `system` with a command that lives for some seconds on one thread and `tee -p "exit 0"` on another, many times, and no `tee -p` run waits for the other command. It failed before.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: e3d6f642 32ab982b 45a3a303.

---
id: BL-945
title: Keep another program started at the same moment from holding the pipe of a snip data command on Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/WindowsCommandStart.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerSystemBesideTeeTests.cs, Documentation/Planning/Decisions/ADR-0471-snip-data-looks-for-a-placeholder-s-number-through-the-whole-handle-table.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-945 — Keep another program started at the same moment from holding the pipe of a snip data command on Windows

## Goal

In a .NET program that starts programs on several threads, a `snip data` run on Windows ends when its own command has gone, whatever else was started at the same moment.

## Context

Found by BL-939. `WindowsCommandStart` makes inheritable copies of the pipe ends for as long as `CreateProcess` takes. The command itself gets only its own handles, but a program that another thread starts in that time with `Process.Start` inherits every inheritable handle, so also the end the command reads from. `CommandInput` then closes snip's copy after a second (ADR-0359), the write still finds a reader, and the run waits until that other program ends.

Measured on Windows: `MillerCommand` run on 4 threads with `seqgen --start 1 --stop 3000 then tee -p "exit 0"`, beside a thread that started `ping -n 6 127.0.0.1` every 50 ms: 3 of 101 runs took 5.8 to 6.2 s instead of about 1 s. Without the other thread, 0 of 76 did.

The `snip` executable starts one program at a time and does not have this. The MCP server starts none. The lock `Process.Start` takes is .NET's own and cannot be shared, so programs started by the caller's own code may stay out of reach; those snip starts need not.

## Acceptance criteria

- [x] Notes state which starts can still get a copy of the pipe, and why, with the measurement above run again.
- [x] An Integration test on Windows runs `system` with a command that lives for some seconds on one thread and `tee -p "exit 0"` on another, many times, and no `tee -p` run waits for the other command. It failed before.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

**The goal was already met by BL-878 (ADR-0453), filed and done after this task was written.** A command's pipe ends are not inheritable in snip's process: the command starts
suspended with placeholders and is given its streams then.

Which starts can still get a copy of the pipe:

- `| command` and `tee -p`: the pipe is made with neither end inheritable. Only the command itself is given its end, and what it starts gets it from the command, as with mlr.
- `system`, `exec`, `Process.Start` of the caller or of another snip command: they get every inheritable handle, and so only placeholders, which hold nothing open.
- Out of reach: what the caller of the .NET API makes inheritable itself, and a caller's own handles. snip cannot take .NET's lock in `Process.Start`.

The measurement of Context run again (4 threads, `ping -n 6 127.0.0.1` every 50 ms beside them): 104 runs, 364 pings, longest 2.8 s, none over 4 s.
`MillerSystemBesideTeeTests` against `WindowsCommandStart` as it was before BL-878 failed 6 of 6 runs; one run's message was read, and showed a `tee -p` that took 30.7 s.

**Found by that test, and fixed here (ADR-0471).** In a process with many handles a command now and then failed to start: `The program could not be given its standard
streams.` Windows mostly gives a closed handle's number to the next one, but sometimes only after every other free one, and snip stopped after 1000 copies. With
BL-878's code, 6 of 7 runs of the test failed so; with the fix, 6 of 6 passed.

`MillerProcesses.cs` did not change. A new test file was added rather than a test in `MillerConcurrentCommandTests`, because it changes the process's environment and runs alone.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: e3d6f642 32ab982b 45a3a303.
- 2026-12-26: Doing -> Done. Met by BL-878; test added, and a start failure it found fixed (ADR-0471).

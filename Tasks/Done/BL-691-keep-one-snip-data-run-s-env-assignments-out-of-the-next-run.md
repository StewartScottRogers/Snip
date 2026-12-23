---
id: BL-691
title: Keep one snip data run's ENV assignments out of the next run in the same process
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-678]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRunEnvironment.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcessEnvironment.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProgramSearch.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunEnvironmentTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerProgramSearchTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/OutputVerbAdapterTests.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientRunIsolationTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerEnvironmentDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-691 — Keep one snip data run's ENV assignments out of the next run in the same process

## Goal

What a DSL program assigns to `ENV`, or `--tz` sets, ends with its `snip data` run and changes nothing for the process that called it.

## Context

Found in BL-678 by reading the code, not yet reproduced. `MillerProcessEnvironment.Set` and `Unset` change the real process environment, as mlr does; but mlr's process ends with the run, and `Snip.Api` and `snip-mcp` run many in one process. So a program can unset `MLR_NO_SHELL`, or change `PATH`, `TZ` or `MLRRC`, for every later run there. Within one run the variable is read once, before the program, so that run is safe (BL-678). Idea: each run keeps its own copy of the variables, which `ENV`, the main flags and the child processes of `MillerProcesses` use.

## Acceptance criteria

- [x] A unit test runs a program that unsets `MLR_NO_SHELL` and then a second run in the same process, and the second still starts no program.
- [x] A test shows that a program's child process still sees the `ENV` values the program assigned, as mlr's does.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

- `touches` widened: the class is renamed `MillerRunEnvironment`, because it no longer is the process's environment; `MillerCommand` makes the surroundings anew for each run; `exec` must find its program in the run's `PATH`, which the operating system does not search (`MillerProgramSearch`); tests in the API host and against mlr. No task in Doing names these files.

- `MillerRun.Run` was already over the complexity gate, at 14, before this task; it is split here without a change in behaviour.
- Checked with spaced calls before and after: `Snip.Api` and `snip-mcp` leaked before the change and do not after it. `snip-mcp` runs requests at the same time, so concurrent runs are real there.
- Other process-wide state written in Original, Shared, CommandLine and Hosts: only gdu's terminal UI moves the working directory (BL-713). csvkit registers .NET's code page provider once, which only adds encodings. The console executable replaces its own standard streams, and terminal modes are for the terminal's session. Nothing sets a culture or a console encoding.
- Reading how .NET finds a program by name gave BL-712 for the other ports.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5804df29 5d1ee431 a5ce72dc.
- 2026-12-23: Priority Normal -> High. Reproduced through Snip.Api and snip-mcp: after one run assigned them, later snip data, json and search runs saw MLR_NO_SHELL, TZ, PATH, JQ_COLORS and RIPGREP_CONFIG_PATH.
- 2026-12-23: Doing -> Done. Each snip data run changes its own copy of the environment variables, so no later or concurrent run in the process sees them; its child processes do, as mlr's.

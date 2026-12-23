---
id: BL-691
title: Keep one snip data run's ENV assignments out of the next run in the same process
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-678]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcessEnvironment.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitTests/MillerProcessEnvironmentTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-691 — Keep one snip data run's ENV assignments out of the next run in the same process

## Goal

What a DSL program assigns to `ENV`, or `--tz` sets, ends with its `snip data` run and changes nothing for the process that called it.

## Context

Found in BL-678 by reading the code, not yet reproduced. `MillerProcessEnvironment.Set` and `Unset` change the real process environment, as mlr does; but mlr's process ends with the run, and `Snip.Api` and `snip-mcp` run many in one process. So a program can unset `MLR_NO_SHELL`, or change `PATH`, `TZ` or `MLRRC`, for every later run there. Within one run the variable is read once, before the program, so that run is safe (BL-678). Idea: each run keeps its own copy of the variables, which `ENV`, the main flags and the child processes of `MillerProcesses` use.

## Acceptance criteria

- [ ] A unit test runs a program that unsets `MLR_NO_SHELL` and then a second run in the same process, and the second still starts no program.
- [ ] A test shows that a program's child process still sees the `ENV` values the program assigned, as mlr's does.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the changed libraries.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5804df29 5d1ee431 a5ce72dc.

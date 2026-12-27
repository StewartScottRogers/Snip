---
id: BL-950
title: End a command run through the .NET API that starts a program when the caller ignores SIGCHLD
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Api/Snip.Api.UnitLibrary, Hosts/Api/Snip.Api.UnitTests, Shared/ProgramStart/Snip.ProgramStart.UnitLibrary/ChildExitSignal.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-950 — End a command run through the .NET API that starts a program when the caller ignores SIGCHLD

## Goal

A command that starts a program ends when it is run through `Snip.Api` in a program that ignores `SIGCHLD`.

## Context

Measured on Linux on 2026-12-24 (BL-741): a .NET program started with `SIGCHLD` ignored calls `SnipClients.CreateDefault().RunAsync(["find", "a.txt", "-x", "echo"])`, which does not end; with the signal's default setting it answers. .NET's own `Process.WaitForExit` never ends in such a program either, because .NET installs no handler for an ignored signal. The `snip` and `snip-mcp` executables give the signal its default setting back at their start (ADR-0417). In the API the setting is the caller's and may not change for good.

Not looked into: whether the API can refuse to start a program with a clear message in that state, or should wait for a program's end in another way. `snip data`'s `system` gives `(error)` there, without a hang.

## Acceptance criteria

- [ ] On Linux, in a .NET program started with `SIGCHLD` ignored, the call above ends, with the right answer or an error that says why; the measurement is noted here.
- [ ] The caller's setting of `SIGCHLD` is the same after the call as before it.
- [ ] `Measure-CodeQuality.ps1` passes every gate for the changed libraries.

## Notes

- Start the program from bash (`trap "" CHLD`): dash does not ignore this signal when it is told to.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 47e1b451 900bcbaa 6f19691f.

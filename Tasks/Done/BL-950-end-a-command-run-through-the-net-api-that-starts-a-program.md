---
id: BL-950
title: End a command run through the .NET API that starts a program when the caller ignores SIGCHLD
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Api/Snip.Api.UnitLibrary, Hosts/Api/Snip.Api.UnitTests, Shared/ProgramStart/Snip.ProgramStart.UnitLibrary, Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary/Unix/UnixCommand.cs, Original/Fd/Snip.Fd.Exec.UnitLibrary/ProcessCommandLauncher.cs, Original/Fd/Snip.Fd.Exec.IntegrationTests/ProcessCommandLauncherIgnoredChildExitSignalTests.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing, Original/Bat/Snip.Bat.UnitLibrary/Pager/SystemPagerProcesses.cs, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Running/SystemProcessRunner.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes/SystemChildProcesses.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-24
completed: 2026-12-26
---
# BL-950 — End a command run through the .NET API that starts a program when the caller ignores SIGCHLD

## Goal

A command that starts a program ends when it is run through `Snip.Api` in a program that ignores `SIGCHLD`.

## Context

Measured on Linux on 2026-12-24 (BL-741): a .NET program started with `SIGCHLD` ignored calls `SnipClients.CreateDefault().RunAsync(["find", "a.txt", "-x", "echo"])`, which does not end; with the signal's default setting it answers. .NET's own `Process.WaitForExit` never ends in such a program either, because .NET installs no handler for an ignored signal. The `snip` and `snip-mcp` executables give the signal its default setting back at their start (ADR-0417). In the API the setting is the caller's and may not change for good.

Not looked into: whether the API can refuse to start a program with a clear message in that state, or should wait for a program's end in another way. `snip data`'s `system` gives `(error)` there, without a hang.

## Acceptance criteria

- [x] On Linux, in a .NET program started with `SIGCHLD` ignored, the call above ends, with the right answer or an error that says why; the measurement is noted here.
- [x] The caller's setting of `SIGCHLD` is the same after the call as before it.
- [x] `Measure-CodeQuality.ps1` passes every gate for the changed libraries.

## Notes

- Start the program from bash (`trap "" CHLD`): dash does not ignore this signal when it is told to.
- ADR-0480: no command starts a program that .NET's `Process` would have to wait for; it says why. The signal is read with `sigaction`, never set.
- Measured on Linux (container, 2026-12-26), a .NET program started from bash with `SIGCHLD` ignored, `RunAsync(["find","a.txt","-x","echo"])`: ends, exit 1, `[fd error]: Problem while executing command: cannot run 'echo': this process ignores SIGCHLD, so the end of the program could not be seen`; the signal was still ignored afterwards. Other commands are in ADR-0480.
- `touches` widened to every place that starts a program with .NET's `Process`; no other task in Doing named them.
- `fuzzy` at a terminal ends in that state with `inappropriate ioctl for device`, which does not say why.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 47e1b451 900bcbaa 6f19691f.
- 2026-12-26: Doing -> Done. Through the .NET API a command starts no program it could not wait for while SIGCHLD is ignored, and says why (ADR-0480).

---
id: BL-487
title: Keep .NET from writing ESC[?1h ESC= to the terminal when fzf's finder ends off Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-353]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Platform]
requirement: none
created: 2026-12-22
completed:
---
# BL-487 — Keep .NET from writing ESC[?1h ESC= to the terminal when fzf's finder ends off Windows

## Goal

When the finder ends on Linux or macOS the terminal gets no `ESC[?1h ESC=` (application cursor keys and keypad), which fzf 0.76.0 never writes.

## Context

Found by BL-381. A host around `FzfFinder.RunAsync` with `FzfTerminalFactory.Open()`, published for linux-x64 and run in WSL on a pseudo-terminal with candidates piped in and standard output the terminal (2026-12-22), wrote `ESC[?1h ESC=` after the screen was restored, on a plain Escape with no command run. After a `become` command it did not. The finder writes no such bytes, so .NET does: it sends the terminfo `keypad_xmit` string when it sets the terminal up for `Console` or child processes. The cause is not known yet; look first at the `stty` runs of `Platform/Unix/ShellStty.cs`, the signal registrations of `ProcessExitWatch`, and `Console.OpenStandardOutput`. A shell whose cursor keys depend on that mode may misread them afterwards. ADR-0169, ADR-0161.

## Acceptance criteria

- [ ] The cause is named under Notes, and a run of the finder in WSL on a pseudo-terminal, ended with Escape, Enter and after an `execute`, writes no `ESC[?1h` or `ESC=`; the command and its last bytes are recorded under Notes.
- [ ] `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b4309265 a9ad5c17.

---
id: BL-487
title: Keep .NET from writing ESC[?1h ESC= to the terminal when fzf's finder ends off Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-353]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Platform, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderRequest.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Execution/FzfReloadsTests.cs, Documentation/Planning/Decisions/ADR-0180-fzf-s-finder-writes-its-standard-streams-without-system-console-off-windows.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-487 — Keep .NET from writing ESC[?1h ESC= to the terminal when fzf's finder ends off Windows

## Goal

When the finder ends on Linux or macOS the terminal gets no `ESC[?1h ESC=` (application cursor keys and keypad), which fzf 0.76.0 never writes.

## Context

Found by BL-381. A host around `FzfFinder.RunAsync` with `FzfTerminalFactory.Open()`, published for linux-x64 and run in WSL on a pseudo-terminal with candidates piped in and standard output the terminal (2026-12-22), wrote `ESC[?1h ESC=` after the screen was restored, on a plain Escape with no command run. After a `become` command it did not. The finder writes no such bytes, so .NET does: it sends the terminfo `keypad_xmit` string when it sets the terminal up for `Console` or child processes. The cause is not known yet; look first at the `stty` runs of `Platform/Unix/ShellStty.cs`, the signal registrations of `ProcessExitWatch`, and `Console.OpenStandardOutput`. A shell whose cursor keys depend on that mode may misread them afterwards. ADR-0169, ADR-0161.

## Acceptance criteria

- [x] The cause is named under Notes, and a run of the finder in WSL on a pseudo-terminal, ended with Escape, Enter and after an `execute`, writes no `ESC[?1h` or `ESC=`; the command and its last bytes are recorded under Notes.
- [x] `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

- `touches` widened (no task in Doing held these): `FzfFinderRequest.cs` for the default standard error, the library's CLAUDE.md, ADR-0180, and `FzfReloadsTests.cs`, where a test of BL-381 pressed a key before the search over the reloaded list had ended and failed once in this task's gate.
- Cause: off Windows the first write to any `Console` stream, even an empty one, runs .NET's `ConsolePal.EnsureInitializedCore`, which sends terminfo's `keypad_xmit` to standard output or, when that is redirected, to standard input. The finder writes its selection there, an empty one after Escape. Not `stty`, not `ProcessExitWatch`, and not opening the stream.
- Fix: `FzfStandardStreams` writes to the descriptors itself (ADR-0180).
- Measured 2026-12-22 in WSL: `script -qfc "printf 'one\ntwo\n' | dotnet host.dll --bind 'ctrl-t:execute(...)'"`, a host around `FzfFinder.RunAsync` with `FzfTerminalFactory.Open()` and `FzfStandardStreams.OpenOutput()`, and the same with candidates from a command; standard output the terminal and a file; ended by Enter, Escape, and Enter after an `execute`. Before: the last bytes were `ESC[?25h ESC[?1h ESC=`, then the selection, whenever standard output or input was the terminal. After, in all 12 runs: `ESC[?1049l ESC[?1000l ESC[?1002l ESC[?1006l ESC[?2004l ESC[?25h`, then the selection, with no `ESC[?1h` or `ESC=`; fzf writes none either. `stty -a` was the same before, during the `execute` and after.
- `snip` itself still writes the bytes for every command, through `Snip.Console`: BL-498.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b4309265 a9ad5c17.
- 2026-12-22: Doing -> Done. Off Windows the finder writes its standard streams itself, so .NET no longer sends ESC[?1h ESC= to the terminal when it ends.

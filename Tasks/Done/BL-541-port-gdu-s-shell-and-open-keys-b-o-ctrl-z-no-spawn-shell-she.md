---
id: BL-541
title: Port gdu's shell and open keys (b, o, Ctrl+Z, --no-spawn-shell, --shell, --change-cwd) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Terminal/TerminalScreen.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Terminal/TerminalScreenTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Launching, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Launching, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes, Original/Gdu/Snip.Gdu.Tui.UnitTests/Processes, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiMachine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-541 — Port gdu's shell and open keys (b, o, Ctrl+Z, --no-spawn-shell, --shell, --change-cwd) into snip disk's terminal UI

## Goal

b runs a shell in the current directory, o opens the item in its program and Ctrl+Z suspends off Windows, as gdu 6.0.0 does.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Children start through a seam, with their arguments as a list and never through a shell line.

## Acceptance criteria

- [x] Tests pin the program, arguments and working directory of b and o per platform, the messages of --no-spawn-shell and of a failed start, and that --change-cwd is no longer refused.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Decisions and measurements: ADR-0312.
- `touches` widened: `Processes/` (the gate, finding programs by absolute directories only, starting `o`'s program off Windows, moving the
  working directory by a name's bytes), `TuiMachine.cs` (uses that move), `Terminal/TerminalScreen.cs` (a Ctrl+C meant for the shell's
  program could end the UI when that program died first), `GduAiHelp.cs` and the documents. No other task in Doing names them.
- `change-cwd` is a config file key in gdu 6.0.0; no flag sets it.
- Compared with the pinned Linux gdu 6.0.0 in a container's pseudo-terminal, a framework-dependent build of snip beside it: the arguments, working directory and streams of the
  stand-in programs for `b` and `o` (names with a space, quotes, `&|;$()`, backticks, `%PATH%`, a line feed, a leading dash, a byte that is not UTF-8), `--shell` by name and by
  path, `SHELL` set and empty, missing programs, a directory gone or replaced by a link, `change-cwd`, `--no-spawn-shell`, Ctrl+Z with
  `fg`, the terminal's modes after the shell ended, failed to start, was stopped and was killed, and a terminal closed while the shell ran. The same, but for
  what ADR-0312 lists and where long errors break into lines (BL-574). Texts were compared, not whole screens.
- Windows: gdu was only read, not run. Of snip, moving the directory, running a stand-in shell and failed starts were run by calling the library; the
  keys were not pressed in a Windows console, and `o` never started Explorer.
- macOS: neither was run.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f7247233 96de3cbe.
- 2026-12-23: Doing -> Done. b runs a shell in the listed directory, o opens the item and Ctrl+Z suspends off Windows, as gdu does; change-cwd works.

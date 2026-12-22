---
id: BL-498
title: Keep .NET from writing ESC[?1h ESC= to the terminal in every snip command off Windows
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Snip/Snip.Console/Program.cs, Hosts/Snip/Snip.Console.UnitTests/ProgramTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-498 — Keep .NET from writing ESC[?1h ESC= to the terminal in every snip command off Windows

## Goal

On Linux and macOS no `snip` command writes `ESC[?1h ESC=` (application cursor keys and keypad) to the terminal: the upstreams never do.

## Context

Found by BL-487. `snip find -e json . w` in WSL under `script` starts its output with `ESC[?1h ESC=` (measured 2026-12-22). Off Windows .NET sends terminfo's `keypad_xmit` when `System.Console` is first used: `Program.Main` reads `System.Console.In` for every command, and any write to a `Console` stream or writer does it too, a redirected one included when standard input is the terminal. `FzfStandardStreams` in `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform` writes to the descriptors itself and avoids it (ADR-0180, which also says why a `FileStream` on the descriptor is wrong for a file). The console host may not reference a port (ADR-0004), so it needs its own or a shared one. Standard input that is the terminal must still be read line by line as now.

## Acceptance criteria

- [ ] The bytes of `snip find` and of a command that reads standard input from the terminal, run in WSL under `script`, hold no `ESC[?1h` or `ESC=`, with standard output the terminal and a file; the commands and bytes are recorded under Notes.
- [ ] `{ snip find x; echo next; } > file` in WSL leaves both outputs in the file.
- [ ] `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Console` passes every gate.

## Notes

BL-492 reports a closed output pipe to commands and changes the same file.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3692fa4e 1a87bb9d c2229c39.

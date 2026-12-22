---
id: BL-498
title: Keep .NET from writing ESC[?1h ESC= to the terminal in every snip command off Windows
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests/ProgramTests.cs, Shared/StandardStreams, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Platform, Original/Eza/Snip.Eza.UnitLibrary/EzaConsole.cs, Original/Eza/Snip.Eza.UnitLibrary/Snip.Eza.UnitLibrary.csproj, Directory.Build.props, Snip.slnx]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-498 — Keep .NET from writing ESC[?1h ESC= to the terminal in every snip command off Windows

## Goal

On Linux and macOS no `snip` command writes `ESC[?1h ESC=` (application cursor keys and keypad) to the terminal: the upstreams never do.

## Context

Found by BL-487. `snip find -e json . w` in WSL under `script` starts its output with `ESC[?1h ESC=` (measured 2026-12-22). Off Windows .NET sends terminfo's `keypad_xmit` when `System.Console` is first used: `Program.Main` reads `System.Console.In` for every command, and any write to a `Console` stream or writer does it too, a redirected one included when standard input is the terminal. `FzfStandardStreams` in `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform` writes to the descriptors itself and avoids it (ADR-0180, which also says why a `FileStream` on the descriptor is wrong for a file). The console host may not reference a port (ADR-0004), so it needs its own or a shared one. Standard input that is the terminal must still be read line by line as now.

## Acceptance criteria

- [x] The bytes of `snip find` and of a command that reads standard input from the terminal, run in WSL under `script`, hold no `ESC[?1h` or `ESC=`, with standard output the terminal and a file; the commands and bytes are recorded under Notes.
- [x] `{ snip find x; echo next; } > file` in WSL leaves both outputs in the file.
- [x] `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Console` passes every gate.

## Notes

BL-492 reports a closed output pipe to commands and changes the same file.

`touches` widened: the descriptor stream moved out of Snip.Fzf.Terminal into the new shared `Snip.StandardStreams` rather than be
copied (ADR-0183), and `snip list` asked `Console.WindowWidth`, which writes the bytes too. No task in Doing touched those paths.

Measured on 2026-12-22 in WSL (Ubuntu, .NET 10.0.12, a portable Release build), each command run as `script -qec '<command>' log`, with
the log searched for `ESC[?1h` and `ESC=`. Before, all 22 commands wrote `1b 5b 3f 31 68 1b 3d` first; after, none does and the rest of
each log is the same:

- `snip find -e json . .`: `1b 5b 33 38 3b 35 3b 38 31 6d 73 75 62 2f ...` (`ESC[38;5;81msub/`, the first colour); the same with
  `> file` (nothing on the terminal, `sub/y.json`, `x.json` in the file), with `| cat`, with `-x echo`, and with a missing directory.
- `snip json .a` with `{"a":"é"}`, Enter and Ctrl-D typed: the terminal's echo, then `22 c3 a9 22 0a`; the same with `> file`.
- `data cat`, `csv csvlook`, `fuzzy -f`, `view -`, `duplicates`, each reading typed lines; `view`, `list`, `search`, `disk`,
  `duplicates`, `--version`, and `list` and `search` into a file. `list` still fills 40 and 100 columns.

Before and after are also the same, on Windows and in WSL, for: `{ snip find . w; echo next; } > file`; `>>`; two commands writing one
file through one descriptor and through `>>` (400,000 whole lines); 104,857,601 bytes from `search` to a pipe and a file, from a file on
standard input, and from `data` (same MD5, times within noise); standard output and error into one pipe; bytes that are not UTF-8;
standard input from `/dev/null`, a file, a pipe and a slow pipe. Off Windows with standard input closed (`<&-`), .NET itself puts a pipe
of its own on descriptor 0 and a command waits for it for ever, before and after alike.
Not run: macOS, and a native AOT build for Linux (WSL has no C compiler).

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3692fa4e 1a87bb9d c2229c39.
- 2026-12-22: Doing -> Done. no snip command writes ESC[?1h ESC= to the terminal off Windows; the standard streams are the shared Snip.StandardStreams (ADR-0183)

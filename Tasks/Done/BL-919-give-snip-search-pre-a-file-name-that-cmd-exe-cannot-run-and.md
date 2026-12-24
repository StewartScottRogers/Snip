---
id: BL-919
title: Give snip search --pre a file name that cmd.exe cannot run and find its programs as rg does
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.IntegrationTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepHostname.cs, Conformance/Ripgrep, Documentation/Planning/Decisions/ADR-0398-snip-search-starts-its-programs-as-rg-does-and-gives-cmd-exe-nothing-to-run-in-a-file-name.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-919 — Give snip search --pre a file name that cmd.exe cannot run and find its programs as rg does

## Goal

A file name never becomes part of a command that `cmd.exe` runs when `snip search --pre` starts a batch file, and the programs `snip search` starts are found where rg 16.0.0 finds them.

## Context

Found in BL-716 and measured on Windows on 2026-12-24 with a batch file of our own given to `--pre`. For a file named `d&ver&e.txt`, rg gives it `".\d&ver&e.txt"`; snip gives it `.\d` and `cmd.exe` then runs `ver` and `e.txt`. For `c%OS%.txt`, rg gives `".\c%OS%.txt"` and snip `.\cWindows_NT.txt`. So a file in a folder that a person only searches can run a command. `SystemChildProcessStarter` gives the arguments to .NET, which quotes for ordinary programs and not for `cmd.exe`.

`Shared/ProgramStart` (ADR-0380) has what fd and bat use for this: `RustBatchFileCommandLine`, `SearchPath`, `ProgramStartName`. Read but not measured: off Windows `ExecutableResolver` gives a bare name back and `Process.Start` then looks beside snip and in the current directory before `PATH`, for `--pre`, for `--hostname-bin` and for the decompression programs of `-z`; and a quoted entry of `PATH` with a `;` in it is split. Remove the variable `NoDefaultCurrentDirectoryInExePath` when measuring: it hides the search of the current directory on Windows.

## Acceptance criteria

- [x] For a batch file given to `--pre`, a file name with `&`, `%`, `^` or a quotation mark reaches it as it does from rg, shown by a differential test on Windows.
- [x] Notes record which program rg and snip each run for `--pre`, `--hostname-bin` and `-z` on Linux when the current directory holds one of the name.
- [x] Each difference found is fixed with a unit test, or has a task of its own.

## Notes

`touches` was widened for ADR-0398 and its row in the index; `RipgrepHostname` needed no change, for it starts its program through the
same seam.

Measured on 2026-12-24 against rg 16.0.0 with harmless programs of our own, `NoDefaultCurrentDirectoryInExePath` left out. Windows: 73
command lines, Linux: 81, each run through both programs, before and after the change.

What runs on Linux when the current directory holds a program of the name (`--pre planted`, `--hostname-bin hostname`, `-z` with `gzip`):

| `PATH` | rg | snip before | snip now |
|---|---|---|---|
| full directories only | the one in `PATH`, or none: `No such file or directory (os error 2)`, the system's hostname, the file searched as it is | the one in the current directory, for all three | as rg |
| not set | the one in `/bin` or `/usr/bin`, or none | the one in the current directory | as rg |
| `.` or an empty entry first, or `PATH` empty | the one in the current directory | the same | as rg |
| an empty entry last | the one in an earlier directory; else the one in the current directory | the one in the current directory | as rg |
| `sub`, relative | the one in `sub`; else the next in `PATH` | the one in the current directory | as rg |
| any, with `./planted` or `sub/planted` | that file | that file | as rg |

On Windows neither runs one from the current directory unless `PATH` names it, for all three, before and now.

A batch file given to `--pre` on Windows (`.bat` and `.cmd`): names with `&`, `%VAR%`, a lone `%`, `^`, `!`, brackets, `;`, `=`, spaces
and a leading dash now arrive as from rg. No file name there can have a quotation mark, `|`, `<`, `>` or a line break: rg and snip both
answer `(os error 123)` and start nothing. The unit tests cover those in the argument itself, and a backslash at its end.

Also fixed, each found by the same measurements and with a unit test:

- rg refuses a batch file whose full path has a quotation mark, `^` or `%`. fd does not, so the rule is in ripgrep's port.
- Windows: a quoted entry of `PATH` with a `;`; `my.tool` with `my.tool.exe` beside it; `--pre \dir\x`, `Z:x`, `x\` and `\\?\Z:\x.bat`;
  a missing batch file; a path that ends in a backslash.
- Linux: a file nobody may execute, a directory, and a path with a slash behind a file, each with rg's error.

Left as it is (ADR-0398): `argv[0]` is the full path when the name could find another file, and `Z:pre.bat` in a current directory with
a `%` in its name runs, where rg refuses it; nothing in it is expanded.

Tests against rg 16.0.0, passed/failed/skipped: Windows 461/0/16. Linux 462/2/13 on the first run: one wrong exit code in a new test, since
corrected (the new tests then 12/0/9), and `Log_OnSeveralThreads_HasTheSameLines`, which is BL-821 and passed 4 of 4 runs alone.
Not run on macOS. `Snip.Ripgrep.Searcher.UnitLibrary`: 100% line and branch coverage, no failing member.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 87947850 2c6954d0 88c79b79.
- 2026-12-24: Doing -> Backlog. The computer is rebooted: nothing was written yet, so it starts afresh in the next shift
- 2026-12-24: Backlog -> Doing. Criteria at claim: 87947850 2c6954d0 88c79b79.
- 2026-12-24: Doing -> Done. snip search gives a batch file its file names as rg does, so none runs a command, and finds --pre, --hostname-bin and -z programs as rg does on Windows and Linux (ADR-0398).

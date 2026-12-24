---
id: BL-716
title: Start a program named without a directory only from PATH in every port
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/ProgramStart, Shared/TerminalDevices, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Fd/Snip.Fd.Exec.UnitTests, Original/Fd/Snip.Fd.Exec.IntegrationTests, Original/Fd/Snip.Fd.UnitTests/FdExecWiringTests.cs, Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests/Pager, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Finder.UnitTests/Preview, Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests/Processes, Conformance/Fd, Conformance/Bat, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/FzfPreviewAndBindingTests.cs, Directory.Build.props, .claude/skills/new-project/SKILL.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-716 — Start a program named without a directory only from PATH in every port

## Goal

A program that `snip find -x`, `snip view`'s pager, `snip fuzzy`'s commands or `snip disk`'s shell names without a directory never comes from the current directory where the upstream would not run it.

## Context

Found in BL-691 by reading, not measured for these ports. `Process.Start` looks for a bare name in the program's own directory and the current directory before `PATH` (`CreateProcess` on Windows, .NET's own search elsewhere). So a file named like a common tool, in a folder a person only searches, could run. `snip data`'s `exec` was the same until ADR-0282; `MillerProgramSearch` is the pattern. Look at `ProcessCommandLauncher` (fd), `SystemPagerProcesses` (bat), `SystemProcessRunner` (fzf) and `SystemChildProcesses` (gdu); some may search `PATH` themselves already. ripgrep's `ExecutableResolver` does. Measure each pinned upstream with such a file in the current directory first. If more than one port needs the change, file one task per port, or one for a shared search in `Shared/` (ADR-0004).

## Acceptance criteria

- [x] Notes record, for fd, bat, fzf and gdu, what the pinned upstream and snip each run when the current directory holds a program of the name.
- [x] Each difference is fixed with a unit test, or has a task of its own.

## Notes

Measured on 2026-12-24 on Windows and Linux with a harmless marker program of our own in each place, `NoDefaultCurrentDirectoryInExePath`
left out (some shells set it, and it hides the fault on Windows), then again with the change. "Before" is snip before the change.

What runs when the current directory holds a program of the name:

| Port | The pinned upstream | snip before | snip now |
|---|---|---|---|
| fd 10.5.2, `-x` | none; from `PATH` only, and from the current directory only when `PATH` names it (`.`, a relative or, on Linux, an empty entry). On Windows first fd's own directory, System32 and Windows | the file in the current directory, on both systems, also over `PATH` and System32 (`cmd`, `whoami`) | as fd |
| bat 0.27.0, `--pager` | none, with the same exception | none | as bat |
| fzf 0.76.0, `become`, `execute`, `execute-silent`, `reload`, `transform`, preview, `SHELL`, `--with-shell` | none: `exec: "cmd": cannot run executable found relative to current directory`; the same for a relative or empty entry of `PATH`. On Windows a file in the current directory is refused even when `PATH` has the program too | Windows: the planted `cmd.exe`, the `SHELL` name and `cygpath`. Linux: `./sh` for what gets no process group of its own (`become`, `execute`, `execute-silent`, `transform`), and `tput`, which snip starts by itself | as fzf |
| gdu 6.0.0, `b`, `o` | none: the same words | none, but `not found`, or the one in `PATH`, instead of the refusal | as gdu |

Also fixed, each found by the same measurements:

- fd and bat give a `.bat` or `.cmd` its arguments so that `cmd.exe` runs nothing in them (`&`, `%`, `^`, quotation marks), and refuse
  a line break. snip gave them raw, so with `snip find -x tool.bat` a file named `a&b` ran `b`. Go (fzf, gdu) escapes nothing, nor does snip there.
- Quoted entries of `PATH` with a `;`, `PATH` left out on Linux (fd), `./x` found beside snip or in `PATH` (fd and bat on Linux), an empty
  program name (fd), a file nobody may execute (fd: `Permission denied (os error 13)`), and `my.tool` with `my.tool.exe` beside it.
- fd ends its command errors with `\n` on Windows too; snip wrote `\r\n`.
- fzf's preview shows Go's own reason on Windows.

Left as it is (ADR-0380): the program sees its full path as `argv[0]` when its name could find another file (BL-887), and bat runs a pager
`Z:tool`, relative to a drive's own directory. `--base-directory` is not ported, so its effect on the search was only measured on fd: a `.`
entry of `PATH` then means the new directory.

One search in `Shared/ProgramStart` serves four ports in one task, because no other lane held any of the files; `touches` was widened for it.

Every place that starts a program (BL-878 is about pipes that a program started at the same moment on Windows inherits):

| Place | Starts | BL-878 |
|---|---|---|
| fd `ProcessCommandLauncher` | the `-x`/`-X` command, several at once | affected, as before |
| bat `SystemPagerProcesses` | the pager, one | its input pipe, only with another start in the same process (API) |
| fzf `SystemProcessRunner` with `ProcessTreeChild` | shells of all bindings, the preview, the input command, `cygpath`; several at once on Windows | affected, as before |
| fzf `ProcessGroupChild`, `UnixProcessSpawner` | the same off Windows, with a process group (`posix_spawn`) | no, not Windows |
| gdu `SystemChildProcesses` | the shell on the terminal, `explorer`, `xdg-open`, `open`, clipboard and trash programs | the ones with pipes |
| gdu `UnixDetachedProcess` | `xdg-open`, `open` (`posix_spawn`) | no, not Windows |
| Miller `MillerProcesses` | `system`, `exec`, `--prepipe`, redirects; `exec` by Miller's own Go search | affected |
| Miller `UnixCommandStart`, `WindowsCommandStart` | commands whose streams are given one by one | no: it passes on only the three streams |
| ripgrep `SystemChildProcessStarter` | `--pre`, `--hostname-bin`, the decompression programs of `-z`; several at once | affected |
| `TerminalDevices` `UnixCommand` | `tput`, and `/bin/sh` for `stty` | no, not Windows |
| `Snip.Mcp` `CallWorkerProcess` | snip-mcp itself, by its full path | see BL-878 |

eza, jq, csvkit and duff start none. Follow-ups: BL-886 (ripgrep's `--pre` has the same fault with batch files, measured) and BL-887.

Tests against the pinned upstreams, passed/failed/skipped. Windows: fd 151/0/3, bat 115/0/56, fzf 66/0/167, gdu 271/0/98. Linux: fd 140/0/14,
bat 166/5/0 (BL-808), fzf 233/0/0, gdu 305/5/59 (BL-166); the ten failures are those tasks' own rows. The five new fzf cases fail
against snip as it was before.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 80bcf514 480d2111.
- 2026-12-24: Doing -> Done. fd, bat, fzf and gdu find a program by name as their upstreams do, measured on Windows and Linux; no planted program runs (ADR-0380).

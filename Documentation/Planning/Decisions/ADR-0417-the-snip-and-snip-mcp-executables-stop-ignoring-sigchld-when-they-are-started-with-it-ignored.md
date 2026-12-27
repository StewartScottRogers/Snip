# ADR-0417: The snip and snip-mcp executables stop ignoring SIGCHLD when they are started with it ignored

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-741)

## Context

A program keeps `SIGCHLD` ignored when the program that starts it ignores it. Linux then throws away how each of its children ended,
and `waitpid` answers `ECHILD`. .NET respects the ignored signal: it installs no handler for it, so `Process.WaitForExit` never ends
(measured with a .NET program that only starts `/bin/true`). Measured on Linux on 2026-12-24, each started with the signal ignored:

| Started | Snip before | Pinned upstream |
|---|---|---|
| `snip fuzzy`, any use on a terminal; `snip disk`'s terminal UI | hung before the first screen | works |
| `snip view` with a pager, and at a terminal without one | hung | works |
| `snip find -x`, `-X` | hung | fails, `No child process (os error 10)`, exit 1 |
| `snip search --pre`, `-z` | hung | fails the same way, exit 2 |
| `snip data`, `system` and `exec` | gave `(error)` | works |
| `snip data`, pipes and `--prepipe`; `snip fuzzy --filter` with `FZF_DEFAULT_COMMAND` | worked | works |
| `snip-mcp`, any tool call | hung | - |

What a started program sees: Go gives the signal its default setting in the children of fzf, mlr and gdu. fd and bat pass the ignored
signal on, and so does rg by the same Rust library (its own case could not show it).

## Decision

1. **`ChildExitSignal.StopIgnoring` is the first line of both executables' `Main`.** It gives `SIGCHLD` its default setting with the C
   library's `signal`, before .NET has started a program or looked at the signal. One place covers every command, and the children of
   `snip fuzzy`, `snip data` and `snip disk` get the default, as their upstreams' do.
2. **`snip find` and `snip search` work where fd and rg fail.** Copying an error that comes only from how the upstream was started
   helps nobody.
3. **The programs `snip find`, `snip search` and `snip view` start get the default, not the ignored signal.** `Process.Start` cannot give a
   child another setting, and ignoring it for a moment around each start would lose the end of another child.
4. **The .NET API does not call it.** There the process is the caller's, and so is the setting.

## Consequences

- A program that ignores `SIGCHLD` and runs a command through the .NET API waited for ever when the command started a program, as it
  does with any `Process` of its own. ADR-0480 has the commands start none there.
- macOS uses the same call with its own signal number. It was not measured by hand; the Integration tests run there.
- dash does not ignore `SIGCHLD` after `trap "" CHLD`, so a test of this starts from bash.

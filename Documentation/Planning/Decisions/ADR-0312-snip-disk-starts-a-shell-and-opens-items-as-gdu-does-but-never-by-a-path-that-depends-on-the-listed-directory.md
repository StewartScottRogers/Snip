# ADR-0312: snip disk starts a shell and opens items as gdu does, but never by a path that depends on the listed directory

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-541)

## Context

gdu 6.0.0's `b` moves the process to the listed directory and runs a shell there, `o` gives the selected item's path to
`xdg-open`, `open` or `explorer`, and Ctrl+Z stops the process. Its MIT source was read; the Linux build was measured in a
pseudo-terminal with a stand-in shell and a stand-in `xdg-open`. **Not measured:** gdu on Windows and macOS, whose behaviour here is
read from the source, so that no window opened on a computer in use.

| Case | gdu on Linux, measured |
|---|---|
| a name with spaces, quotes, `&`, `;`, `$()`, a line feed, a leading dash or a byte that is not UTF-8 | one argument, the absolute path, its bytes unchanged |
| the streams of the program `o` starts | `/dev/null` |
| `SHELL` set but empty (unset, `/bin/bash`, was only read) | `Error executing shell: exec: no command` |
| `--shell ./evil`, with an `evil` in the scanned directory | runs that one |
| the listed directory gone; replaced by a link | `Error changing directory: chdir <path>: no such file or directory`; the shell runs where the link leads |
| an export whose root is `-h` | `o` gives `xdg-open` the argument `-h/f` |
| Ctrl+Z where no shell can continue it | takes no key any more: the system ignores `SIGTSTP`, and gdu waits for `SIGCONT` (the cause was read) |

## Decision

- **Programs, arguments, directory and messages are gdu's.** No shell reads a name. The working directory stays where `b` moved it.
- **A shell given as a relative path is refused**, from `--shell`, the config file, `SHELL` or `COMSPEC`, in the words Go has for it: `exec: "./evil":
  cannot run executable found relative to current directory`. The process has just moved to the scanned directory, so gdu's way runs a
  program that whoever filled that directory chose. For the same reason a program that a relative directory in `PATH` gives is refused, on Windows also
  `C:x` and `\x` (ADR-0380; until then such a directory was skipped).
- **`o` and `b` refuse a path that is not absolute.** Only an imported export has one. It could be a switch (`-h/f`, or `/select,...` for
  Explorer), an address, or a place that depends on the working directory. On Windows a path with `"` or `/` is refused too, and
  the path is never given to an `explorer` that `PATH` resolves to a batch file, because `cmd.exe` would read it as part of a command.
- **On Windows, `o` on an executable or a script runs it.** gdu gives the path to `explorer`, which does what a double click does:
  `.exe`, `.bat`, `.cmd` and `.js` files start, with only the warnings Windows itself gives. Snip does the same and does not
  ask first. `--no-spawn-shell` turns it off, together with `b`. On Linux and macOS the desktop's `xdg-open` or `open` decides.
- **Off Windows `o` starts its program with the C library's `posix_spawn`.** `Process.Start` can only give it pipes, which break when
  snip ends, and it would change a name that is not UTF-8 into another file's. `b` moves by the name's bytes through the runtime's own `chdir`
  (ADR-0297); the config file's `change-cwd` does too.
- **Ctrl+Z waits at most a second for `SIGCONT`** when the system did not stop the process, then goes on, where gdu hangs. On Windows it
  does nothing.
- **Ctrl+C typed for the program that has the terminal does not end snip.** The interrupt can be noticed just after that program has ended, so
  one is still ignored for a second after the terminal is taken again.
- **`SystemChildProcesses` asks `SideEffectGate` before every start**, for these keys and all later ones.

## Consequences

- `GduLaunchDifferentialTests` and `GduSuspendDifferentialTests` (Linux) and `GduShellScreenDifferentialTests` (Windows, `b` only) compare these keys
  with the pinned gdu, always with stand-ins (BL-768). Of the differences above, those for a relative shell, an export's path, a signal and Ctrl+Z have tests on
  Linux that say what each program does. `b` on Windows is thereby measured; `o` there still is not, because Explorer opens a window.
- A shell ended by a signal reads `exit status 137` where gdu says `signal: killed`: .NET does not tell the two apart.
- Explorer splits its command line at commas by rules of its own. Go and .NET write the same command line, so a name with a comma
  should open as from gdu; that was not measured.
- An export may name a `\\server\share` path. `o` then makes Windows contact that server, as gdu does.
- `posix_spawn` is now called by two ports, which may not reference each other (ADR-0004).

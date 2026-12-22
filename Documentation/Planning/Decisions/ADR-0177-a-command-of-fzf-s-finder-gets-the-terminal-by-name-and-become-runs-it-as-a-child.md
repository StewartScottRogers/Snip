# ADR-0177 — A command of fzf's finder gets the terminal by name, and become runs it as a child

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-381)

## Context

The finder's candidates usually come through standard input and its selection goes to standard output, so the command of
`execute` or `become` cannot simply inherit them: fzf 0.76.0 opens the terminal for it. `System.Diagnostics.Process` can
only pass the finder's own streams on or make pipes. fzf's `become` on Linux and macOS replaces its own process with
`exec`, which the base class library does not offer.

## Decision

- **`FzfInputMode.Terminal` and `FzfOutputMode.InheritOrTerminal`** say which streams are the terminal when the finder's own
  are redirected. On Unix `/bin/sh` opens `/dev/tty` for them and then `exec`s the program, so no process is added. On
  Windows the finder's own standard handles are `CONIN$` and `CONOUT$` while the child starts, under a lock.
- **`become` runs its command as a child** once the terminal is restored, and the finder exits with its exit code.
- **A shell is looked up before it starts on Unix**, as Go does, because `/bin/sh` would otherwise answer for a missing one
  and fzf's own words would be lost.
- **A `reload` command still running is killed before a `become` command starts.** fzf leaves it running (measured).

## Consequences

Run on 2026-12-22 in a small host around the finder. On Linux (WSL, a pseudo-terminal), beside the pinned fzf: the streams
each command gets, Ctrl-C ending only the command, the exit codes and the `become` error text were the same. On Windows 11
(a hidden console), without fzf beside it: `execute` read the keys typed and saw the console on all three streams, and
`become` gave its exit code; the text for a missing shell is from Go's source, not measured. macOS was not run. A `become` command has the finder as its parent, where fzf's keeps fzf's process ID.

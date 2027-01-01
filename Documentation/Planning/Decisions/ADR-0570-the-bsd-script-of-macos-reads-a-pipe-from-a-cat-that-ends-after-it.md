# ADR-0570 — The BSD script of macOS reads a pipe from a cat that ends after it

- **Status:** Accepted
- **Date:** 2026-12-28
- **Decided by:** Claude under Stewart's delegation (BL-883)

## Context

ADR-0564 gave macOS's `script` a FIFO as its standard input. On GitHub's macOS all 46 rows of
`GduTerminalDifferentialTests` then failed with `script: tcgetattr/ioctl: Operation not supported on socket`.

Apple's sources say why. `script.c` asks `tcgetattr` about its standard input and goes on without a terminal only on `ENOTTY`
or `ENODEV`. XNU makes a FIFO of two connected local sockets (`fifo_vnops.c`), and passes an `ioctl` on it to the socket,
which answers `EOPNOTSUPP`. An anonymous pipe is not a socket there: `pipe_ioctl` (`sys_pipe.c`) answers `ENOTTY`. .NET makes
a child's redirected streams with `pipe`, but the harness closes a child's standard input at once, and the input of `script`
must not end while the program runs.

## Decision

On macOS `PseudoTerminalRunner` runs, through `/bin/sh`, `cat fifo | script ... 3>fifo`. The standard input of `script` is the
pipe from `cat`. `cat` reads a FIFO whose only writer is file descriptor 3 of `script`, on which nothing is written, so `cat`
ends, and closes the pipe, only after `script` has ended. The exit code of the pipeline is that of `script`.

This replaces the decision of ADR-0564.

## Consequences

- No process has to be stopped and nothing is timed: `script` ends when the program ends, and `cat` ends when `script` does.
- Tried on Linux with the `script.c` of Apple's `shell_cmds` compiled there: 46 of 46 rows pass, no end-of-file character is
  echoed and the exit code arrives. Linux's kernel does not refuse a FIFO as XNU does, so only the macOS job of the
  Integration tests workflow shows that `script` accepts the pipe.

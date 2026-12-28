# ADR-0564 — The BSD script of macOS gets a FIFO that never ends as its input

- **Status:** Superseded by ADR-0570
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-883)

## Context

`GduTerminalDifferentialTests` compares what gdu and `snip disk` write to a pseudo-terminal, made by `script`. macOS's `script`
takes the command as the arguments after its file, not through `-c`. When its standard input ends, it types an end-of-file
character into the terminal, which may echo it into the output at no fixed place. The harness closes a child's standard input
at once. It may also give it as a socket, which this `script` refuses.

## Decision

On macOS `PseudoTerminalRunner` runs `script` through `/bin/sh`, which makes a FIFO in a temporary directory of the run and
opens it read-write as the standard input of `script`. The FIFO has a writer as long as `script` runs, so its input never ends.
On Linux util-linux's `script` is run as before.

## Consequences

- No process has to be stopped and nothing is timed: `script` ends when the program ends.
- Tried on Linux only, with the `script.c` of Apple's `shell_cmds` compiled there. The behaviour of macOS's terminal is shown
  by the macOS job of the Integration tests workflow.

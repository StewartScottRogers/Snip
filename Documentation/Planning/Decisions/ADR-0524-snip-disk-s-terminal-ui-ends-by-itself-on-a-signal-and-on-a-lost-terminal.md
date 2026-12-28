# ADR-0524: snip disk's terminal UI ends by itself on a signal, and on a lost terminal

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-550)

## Context

`snip disk`'s terminal UI gave the terminal back on a termination signal, and the signal then ended the process. A terminal that was
closed under it ended it with two unhandled exceptions.

gdu 6.0.0 on Linux, measured in a pseudo-terminal, with its `internal/tui` (MIT):

- `SIGHUP`, `SIGINT`, `SIGQUIT`, `SIGTERM` and `SIGPIPE` each end it with exit 0, the terminal given back and the progress
  indicator cleared, whatever page is shown.
- `SIGINT` during a scan stops the scan and keeps the UI, unless `ctrl-c-quits` is set.
- A signal sent while a shell has the terminal is acted on once the shell has ended.
- A terminal closed under it ends it with exit 1 and `Error: EOF`.

## Decision

1. **Off Windows the UI takes `SIGHUP`, `SIGINT`, `SIGQUIT` and `SIGTERM` and ends by itself** (`ProcessExitWatch`, `TerminalScreen`,
   `TuiSession.ReceiveSignal`). The handler only notes the signal; the UI's thread acts on it, so what runs at the end still runs.
2. **A terminal that cannot be read or written any more ends the UI** with exit 1 and `Error: EOF`. A signal seen at the same moment
   comes first. A write to standard output or error that fails after the UI is ignored, since either may be that terminal.
3. **`ProcessExitWatch.Start` of two arguments does what it did**, so `snip fuzzy` and `snip view` are unchanged.
4. **On Windows nothing changes**: gdu's answer to a console that closes or to Ctrl+Break was not measured.

## Differences left

- `SIGPIPE` does nothing to `snip disk`, which .NET ignores.
- `SIGINT` sent while a shell or another program has the terminal is left to that program (the terminal's Ctrl+C), where gdu quits
  once the program ends.

# ADR-0180 — fzf's finder writes its standard streams without System.Console off Windows

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-487)

## Context

After the finder ended on Linux the terminal got `ESC[?1h ESC=`, which fzf 0.76.0 never writes and which changes what the
cursor keys send. .NET 10 writes it: off Windows, the first write to any `Console` stream sets the terminal up for .NET
(`ConsolePal.EnsureInitializedCore`) and sends the terminfo string `keypad_xmit` to standard output or, when that is
redirected, to standard input, if either is the terminal. The finder's write of its selection did it, even an empty one after
Escape. `stty`, the signal registrations and opening a `Console` stream do not.

## Decision

- **`FzfStandardStreams`** opens standard output and error for the finder. Off Windows they call libc's `write` on
  descriptors 1 and 2; on Windows they are the `Console` streams, which write no such bytes.
- **Not a `FileStream` on the descriptor.** It writes to a file at a position of its own and leaves the descriptor's where it
  was, so in `{ snip fuzzy; echo next; } > file` the next command would overwrite the selection.
- **Not undoing the mode afterwards** (`ESC[?1l ESC>`): fzf writes neither, and the user's terminal may have had it on.

## Consequences

Measured in WSL on a pseudo-terminal: with candidates from a pipe and from a command, standard output the terminal and a
file, ended by Enter, Escape, and Enter after an `execute`, no `ESC[?1h` or `ESC=` is written and `stty -a` is as before.
macOS was not run. `Snip.Console` still uses `Console` for every command, so `snip` itself writes the bytes until BL-498.

# ADR-0535 — snip view ports bat's builtin pager from minus

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-554)

## Context

`--pager=builtin` is a pager inside bat: the crate minus 5.7.2 (MIT, Bat.md), set up in `src/output.rs` with minus's default key
bindings plus Home and End. ADR-0198 left it out at a terminal (exit 2). The other ports may not be referenced (ADR-0004), and the
terminal itself is `Shared/TerminalDevices`.

## Decision

- **It lives in `Original/Bat/Snip.Bat.UnitLibrary/Pager/Builtin`**, translated from minus: the keys, the number typed before them,
  the prompt row, line numbers, sideways scrolling, follow mode and the search prompt with its preview.
- **It prints on its own thread and shows text as it arrives**, so that standard input without an end is paged. Once the user
  leaves, the next write fails and the thread is not waited for. A printer more than 64 KiB ahead of the pager waits for it, where
  minus queues without limit, so that `q` is answered however fast an endless input arrives.
- **Leaving it exits 0, and an input that failed is not reported.** minus ends the process inside the pager, before bat prints the
  error (read in the source; not measured, there being no terminal in the factory).
- **It asks `SideEffectGate` before it opens the terminal** (ADR-0213). The MCP server and the .NET API never reach it: their output
  is not the process's terminal. A terminal that cannot be opened is treated as output that is not one.
- **The terminal is given back on every way out**: quitting, an exception, cancellation, a signal that ends the process. Ctrl+C
  arrives as a key in raw mode and quits.
- **The whole screen is drawn again when it changes**, inside a synchronised update, where minus scrolls the part that moved.
- **Searches are .NET regular expressions without backtracking**, so that no term can hang the pager. Rust's regex is near but not
  the same.
- **Where minus, by its source, would crash, loop or drop what is typed, snip does not** (a search without a match, `2n` near the
  end, capital letters at the search prompt). Dragging with the mouse marks nothing; the wheel scrolls five rows. These are one line
  in `KnownDifferences.txt`.

## Consequences

The screen's bytes are not minus's: no differential test compares them, and none can run without a terminal. The keys are pinned by
unit tests over a fake terminal. It has not been tried at a real terminal by a person.

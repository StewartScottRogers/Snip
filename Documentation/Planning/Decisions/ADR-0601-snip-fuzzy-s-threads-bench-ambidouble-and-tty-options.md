# ADR-0601 — `snip fuzzy`'s `--threads`, `--bench`, `--ambidouble` and tty options

- **Status:** Accepted
- **Date:** 2027-01-01
- **Decided by:** Claude under Stewart's delegation

## Context

Finding GF-0003: fzf 0.76.0 takes `--threads`, `--bench`, `--ambidouble`, `--no-ambidouble`, `--no-tty-default` and
`--tty-default`, and `snip fuzzy` refused them. Their values and messages were measured on the pinned `fzf.exe` on
Windows; what they do was read in fzf's source (MIT).

## Decision

- **`--threads`** spreads the ranked search of `-f` over that many threads, at most one per processor. Without it, and in
  the finder, snip matches on one thread, where fzf uses one per processor: only speed differs. fzf allocates for every
  thread asked for and with `--threads=2000000000` ends out of memory; snip does not follow it there.
- **`--bench`** runs as long as asked, as fzf does: `--bench=2562047h` was still running on both when stopped after 20
  seconds. A host can cancel it. snip keeps the count, total, least and most of the times, not every time as fzf does, so
  its memory does not grow. It searches at least once, where fzf has no line to print if none fits.
- **`--ambidouble`** (also `RUNEWIDTH_EASTASIAN=1`) counts East Asian ambiguous characters as two columns, from the
  table of uniseg v0.4.7, which fzf measures with. fzf keeps the setting in a global; snip keeps it in an `AsyncLocal` of
  `FzfDisplayWidth`, set around one finder run, so that runs of the .NET API do not share it and every width
  calculation need not be handed it. Borders take three columns a side and the scrollbar becomes `|`, as in fzf.
- **`--tty-default=DEVICE` and `--no-tty-default`** choose the device off Windows as fzf's `openTty` does, finding
  standard error's terminal with `ttyname_r`. A name that is not a terminal is never written to. Windows ignores them,
  as fzf does. `stty` is given the device as a shell argument, never as part of the command.

## Not checked

The screens under `--ambidouble` and the opening of another terminal device need a terminal on Linux or macOS and were
not compared with fzf.

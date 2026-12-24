# ADR-0338 — snip find lays out fd's help as clap does, and prints fd's version

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-795)

## Context

`snip find` refused `-h`, `--help`, `-V` and `--version` as not yet ported, although fd's errors end in "For more information, try
'--help'." Measured with the pinned fd 10.5.2 on Windows x64 and Linux x64. macOS was not measured: there `snip find` answers as on Linux.

- The first of these options on the command line wins, and fd reads nothing after it. An invalid argument before it is the error it
  always is, exit 2. After `--`, or inside a `-x` command, they are ordinary text.
- The help is wrapped at the width of the first of standard output, error and input that is a terminal, else at `COLUMNS`, and at 98
  columns when that is less or neither tells. So `fd --help | less` fits the terminal.
- Headings and option names are bold when `NO_COLOR` is empty or not set and either `CLICOLOR_FORCE` is not empty, or standard output is a
  terminal and `CLICOLOR` is not `0`. With `TERM=dumb`, or without `TERM` off Windows, a terminal also needs `CLICOLOR` or `CI` to be
  set. fd's own `--color` has no say.
- When the text cannot be written, because the reader has gone or the disk is full, fd says nothing and exits 0.
- The usage line names the program (`fd.exe` on Windows), and only fd for Linux and macOS lists `--owner`.

## Decision

- **The help is laid out, not stored.** `snip view` and `snip search` embed their upstream's help as printed, but one stored text cannot
  follow the width. `FdHelpContent` holds fd's words (MIT), and `FdHelpText` and `FdHelpWrapping` place them as clap does. A unit test holds
  the digest of what fd printed at all widths from 0 to 99, short and long, plain and coloured, for Windows and Linux.
- **`--version` prints `fd 10.5.2`**, not Snip's version, as the other ports of upstreams whose text Snip may copy print theirs (ADR-0002).
  `snip --version` gives Snip's.
- **The help is fd's, unchanged, though it describes options `snip find` refuses**, as in ADR-0176. `snip find`'s section of
  `snip --ai-help` lists every one of them, and a unit test compares that list with what the parser refuses.
- **An option not yet ported before `--help` is still refused** (`snip find -l --help`), where fd prints its help. Whether fd takes the next
  argument as that option's value, or finds the value invalid, is part of porting the option, and the refusal says what is wrong.

## Consequences

- Porting an option removes it from the list in `FdAiHelp`; the unit test fails until that is done.
- A new pinned fd needs `FdHelpContent` compared with its `src/cli.rs`, and the digests measured again.
- fd colours its error messages too. `snip find` still prints them plain (BL-799).

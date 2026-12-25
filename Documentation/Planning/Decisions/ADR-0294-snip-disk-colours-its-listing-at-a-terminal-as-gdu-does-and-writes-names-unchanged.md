# ADR-0294: snip disk colours its listing at a terminal as gdu does, and writes names unchanged

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-308)

## Context

ADR-0148 ported gdu's coloured listing but nothing chose it. gdu 6.0.0 was measured on a Linux pseudo-terminal (`script`, with
`stty -onlcr`) and in a Windows console window. Its MIT source, and that of its colour library fatih/color v1.19.0, were read.

| At a terminal, with `-n`, `-p`, `-s`, `-t` or `-d` | gdu prints |
|---|---|
| nothing else, `TERM` unset, empty or `DUMB`, `NO_COLOR` empty | wide columns, coloured |
| `NO_COLOR` set to anything else, even `0`, or `TERM` exactly `dumb` | wide columns, no escape |
| `-c`, or `no-color: true` in the config file | the plain form it prints to a pipe, whatever the variables say |
| `no-color: true` in the config file and `--no-color=false` | wide columns, coloured |
| `style:` in the config file | the same colours as without it: those are the terminal UI's |

`--show-disks` paints each size's number bold yellow and the percentage, sign included, bold red, padded to 20 and 16 characters
with the escapes counted. Its heading keeps the plain widths, so the columns do not line up under it with `NO_COLOR`.

## Decision

- `GduTerminalColours` chooses the form for listings, imported ones included, and for the mounted disks.
  `BoldColourText.FromEnvironment` reads `NO_COLOR` and `TERM`.
- **A Windows console is told to act on escapes.** A console window starts with that off (measured: mode 3) and would show
  `←[33;1m`. gdu turns it on at start and leaves it on; snip does so too, but only when it is about to write escapes. ADR-0450 moved the call to the executable.
- **Names are written unchanged, as gdu does.** A name holding an escape sequence, a line break, a carriage return, a C1
  control or a bidirectional override reaches the terminal raw in every form, `-c` included. So a file's name can recolour the
  screen, set the window's title or forge a line. ADR-0002 asks for gdu's bytes; whether snip should differ here is BL-732.

## Consequences

- `GduTerminalDifferentialTests` compares both programs on a pseudo-terminal, on Linux.
- Without `-p`, gdu also writes a progress line to the terminal and blanks it before the listing. snip does not yet (BL-730).

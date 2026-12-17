# ADR-0069 — csvkit's argparse port pins CPython 3.14.11 and ports only what csvkit's parsers use

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-142)

## Context

ADR-0066 makes CPython 3.14's `argparse` part of csvkit's oracle, but names no patch release,
and `argparse` changed between 3.14 patch releases (3.14.0 to 3.14.5 reworked how usage is split
into parts; 3.14.2 stopped colour codes leaking into invocation widths). No csvkit installation
exists to measure, so the port reads the source. `argparse` also offers far more than csvkit
uses: subparsers, argument groups, mutually exclusive groups, `fromfile_prefix_chars`,
`append`, `count`, `parse_intermixed_args`, custom `usage=` and formatter classes.

## Decision

- `Snip.Csvkit.Arguments` translates `Lib/argparse.py`, `Lib/textwrap.py` (`wrap` with argparse's
  settings) and `Lib/_colorize.py` (`can_colorize`, the `Argparse` theme, `decolor`) at tag
  **v3.14.11**, the newest 3.14 release on 2026-12-17; its `argparse.py` is identical to 3.14.8's.
  CPython is under the PSF License Version 2, confirmed from `LICENSE` at that tag; the notice
  is recorded in `Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md`.
- It ports what csvkit 2.2.0's parsers reach: `store`, `store_true`, `store_false`, `help`,
  `version`, `type=int`, `choices`, `const`, `nargs` absent, `?`, `*`, `+` and an integer, `-`
  as the only prefix character, `allow_abbrev`, combined short flags, `--`, negative-number
  operands, `parser.error`, the usage and help layout and colour. The rest of `argparse` is
  added when a csvkit tool needs it, as its own task.
- Width follows `shutil.get_terminal_size`: `COLUMNS` when it is a positive Python `int`, else the
  terminal's width when standard output is one, else 80. Colour follows `can_colorize` for
  standard output, with Windows consoles taken to support virtual terminal sequences.
- Python's own crash on a malformed `%` help string (`KeyError`, `ValueError`) is a
  `KeyNotFoundException` or `FormatException` here: it is a programming error in a tool's
  parser, never reachable from the command line.

## Consequences

- Each pinned output is a unit test citing the source line, not a measurement (ADR-0066).
- A later CPython patch release that changes `argparse` output is a new decision, not a drift.

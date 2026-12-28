# ADR-0527: snip csv reads PYTHONIOENCODING as Python and csvkit each do

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-989)

## Context

Measured with csvkit 2.2.0 under CPython 3.14.11. Two programs read the variable. CPython takes it as `encoding:errors`, either
part optional, for its own standard streams, and cannot start with an encoding it does not know: a fatal error, exit 1, for
every tool and every option. csvkit takes the whole value, unsplit, as the default of `-e` (`cli.py` line 207), and reconfigures
standard input with it (line 276). So `utf-8:surrogateescape`, `utf-8:bogus`, `:replace` and an empty value all end a run that
reads input in `LookupError: unknown encoding: <value>`, and `-e` overrides them. `utf-8:` reads as `utf-8`.

## Decision

- snip csv keeps csvkit's reading of the whole value, although Python alone would accept it: it is what csvkit does.
- Every tool that reads standard input looks `-e` up first, as `reconfigure` does.
- An encoding part snip does not know stops the run before any tool, with exit 1 and the last line of Python's message,
  `LookupError: unknown encoding: <part>`. The rest of that message names a thread's address and cannot be matched.
- What the value does to the encoding of the tools' output is not ported; it is listed in `KnownDifferences.txt`.
- An MCP call never sees the variable (`UserSettingsGate`, ADR-0440).

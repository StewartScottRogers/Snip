# ADR-0067 — snip csv takes the csvkit tool name as its first operand

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-025)

## Context

csvkit is fourteen executables (`csvcut`, `csvgrep`, `in2csv`, ...), each with its own options,
not one program with subcommands. Snip exposes it as one command, `snip csv` (ADR-0002 wants
a script unable to tell Snip from the upstream).

## Decision

`snip csv <tool> [arguments]` runs csvkit's `<tool>` with `[arguments]`, where `<tool>` is the
executable's exact name (`csvcut`, not `cut`). Replacing `csvcut` with `snip csv csvcut` in a
script changes nothing else: argparse's `prog`, and so every usage, error and `-V` line, stays
the tool's own name. `snip csv` with no tool, or with a name that is not a csvkit executable,
prints a usage line naming the tools to standard error and exits 2, the code argparse gives a
usage error.

## Consequences

- The wiring in `Snip.Csvkit.UnitLibrary` is a table from tool name to part, one line per tool.
- A tool not yet ported answers through `NotYetPorted.Report`.
- `snip --ai-help csv` lists the tools by their csvkit names.

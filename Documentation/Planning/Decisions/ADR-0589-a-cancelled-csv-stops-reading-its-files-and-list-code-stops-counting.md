# ADR-0589: A cancelled csv stops reading its files and saves no database, and list --code stops counting

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1025)

## Context

ADR-0587 left `csv` with a file operand, and `list --code`, returning only after their work: a caller's time limit did not hold for them.

## Decision

1. **csvkit.** `CsvkitCommand` gives every tool its files through `Snip.Cancellation`: the opening is waited for under the token,
   and each read looks at it first. All fourteen tools open their `FILE` operands this way, so no tool changed.
2. **A cancelled csvsql or sql2csv saves nothing.** `DatabaseConnection.UseThenClose` closes a failed use by saving what was
   committed, as csvkit does; a cancelled use saves nothing. A database file holds what it held before the run, and one the run
   had to create stays as the empty file it was created as.
3. **eza.** `CodeCounter` takes the token and looks at it before each entry and file and at each line, for `--code` and `--loc`.
4. **Writes are still not given the token** (ADR-0587). in2csv reads its whole input again before the first `--write-sheets` file.

## Consequences

- Work in memory between reads, such as csvkit's type inference and sorting, runs to its end. So does the read of one file that
  eza counts, and a database file sql2csv or csvsql opens is loaded whole.
- Point 3 of ADR-0587 stands; the late returns in its consequences are what this decision shortens.

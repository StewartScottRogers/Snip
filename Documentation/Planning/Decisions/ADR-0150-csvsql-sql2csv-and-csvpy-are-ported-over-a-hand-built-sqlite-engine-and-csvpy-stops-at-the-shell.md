# ADR-0150 — csvsql and sql2csv run over a hand-built SQLite engine; csvpy stops where the Python shell would start

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-158)

## Context

csvkit 2.2.0's last three tools need things the BCL lacks (ADR-0066 oracle: csvkit 2.2.0 source, agate
1.14.2, CPython 3.14; ADR-0067 invocation; ADR-0004 one library per part).

- `csvsql` (`csvkit/utilities/csvsql.py`) reads each CSV into an agate table. With no `--db` and no
  `--query` it prints one `CREATE TABLE` per file, made by agate-sql 0.7.3's `to_sql_create_statement`
  through SQLAlchemy's DDL compiler for `--dialect`. With `--query` and no `--db` it sets the connection
  to the in-memory `sqlite://` and turns `--insert` on. With a connection it creates tables and inserts
  rows (`Table.to_sql`), runs `--before-insert`, `--query` and `--after-insert` statements through
  `exec_driver_sql`, and prints the last statement's rows as CSV.
- `sql2csv` (`sql2csv.py`) runs one query (`--query`, a file or standard input) on `--db` (default
  `sqlite://`) and writes the rows as CSV, with a header row unless `-H`.
- `csvpy` (`csvpy.py`) loads one file as an `agate.csv.reader`, `DictReader` or `agate.Table` and then
  calls IPython's `InteractiveShellEmbed` or `code.interact`, an interactive Python shell.

Snip has no package to lean on (root CLAUDE.md, "BCL first"), no network (Surly's), and runs no Python.

## Decision

1. **A SQL engine for SQLite's dialect is built by hand** in `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary`,
   in its own folders (`Lexing`, `Parsing`, `Storage`, `Evaluation`, `Functions`, `Execution`,
   `Session`), so lane tasks do not overlap. It is a subset, honestly bounded: SELECT (joins, WHERE,
   GROUP BY, HAVING, compound selects, ORDER BY, LIMIT, subqueries, common table expressions),
   CREATE/DROP TABLE and INDEX, INSERT, UPDATE, DELETE, transactions, SQLite's type affinity, comparison
   and collation rules, the core scalar, aggregate and date/time functions. A statement outside the subset
   fails with a SQLite-style error through csvkit's own exception path (exit 1), never silently. The oracle
   is SQLite's published documentation (language reference, datatypes, file format; SQLite is public
   domain, no source is read), at the release CPython 3.14's `sqlite3` links, which the first Sql task
   records in the project's CLAUDE.md.
2. **A SQLite database file reader and writer** go in `Snip.Csvkit.Sqlite.UnitLibrary`, so
   `--db sqlite:///file.db` works for `sql2csv` and for `csvsql --insert`; its `Connections` folder parses database URLs and opens a session (it sits here, not in the Sql library, which it would otherwise make circular). It follows the documented file
   format; a write-ahead-log database is refused with a stated error rather than half read.
3. **Only `sqlite` connections are served.** Another scheme (`postgresql://`, `mysql://`, ...) needs a
   driver and the network. Snip answers it as csvkit answers a missing driver, an error on standard error
   and exit 1 (text from SQLAlchemy's and csvkit's source, the task pins it); it never connects.
4. **csvsql's CREATE TABLE output for every dialect is built by hand** in
   `Snip.Csvkit.Agatesql.UnitLibrary` from agate-sql 0.7.3 and SQLAlchemy's type and DDL compilers
   (`--dialect` choices come from the SQLAlchemy release that csvkit 2.2.0's metadata resolves; the task
   names it). Dialects are one file each and register themselves.
5. **csvsql, sql2csv and csvpy each get a tool library** (`Snip.Csvkit.Csvsql`, `Snip.Csvkit.Sql2csv`,
   `Snip.Csvkit.Csvpy`) with csvkit's own argparse checks, messages and exit codes, and the same entry
   point shape as the other tools.
6. **csvpy ports everything up to the shell.** Arguments, the `csvpy cannot accept input as piped data via
   STDIN.` error (exit 2), file open errors, `--dict`, `--agate`, `--no-number-ellipsis` and the load of the
   file are ported, so a bad invocation fails exactly as csvkit's. Where csvkit would start the shell,
   `snip csv csvpy` writes, after a successful load, `csvpy: Snip does not embed a Python interpreter, so
   there is no shell to start.` to standard error and exits 1 (a tool failure, not argparse's 2). This is
   permanent and documented, not `NotYetPorted` (which means "not yet"); `--ai-help` states it. A Python
   REPL is not something Snip can be byte-compatible with, and Snip runs no Python.
7. **Licences (ADR-0003).** csvkit, agate and agate-sql are MIT (recorded). SQLAlchemy's licence is
   confirmed by its own task before any SQLAlchemy source is read; no Agatesql task reads it earlier.
8. ADR-0004: Snip.Csvkit.Sql and Snip.Csvkit.Sqlite serve csvkit only. gdu's database storage (BL-278) is a
   different upstream's concern and does not share code with them.

## Consequences

- `snip csv csvsql --query "select 1"` and `snip csv sql2csv --query "select 1"` run without a database
  server; non-SQLite databases are unreachable and say so.
- The SQL engine is the largest new piece; it is split into small tasks per folder and file, one function
  or dialect per file.
- Differential tests for these tools end Inconclusive like the rest of csvkit (ADR-0066); output is pinned
  from source and SQLite documentation, each test citing its source.
- BL-156 wires csvsql, sql2csv and csvpy through `NotYetPorted.Report` until the part libraries land; a
  wiring task then replaces those three lines.

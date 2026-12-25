# Snip.Csvkit.Csvsql.UnitLibrary

csvkit 2.2.0's csvsql: its arguments and `main`'s checks; with no connection (no `--db` and no `--query`), one `CREATE TABLE`
per input file in `--dialect`; with one, the tables loaded into a sqlite database and SQL run on it (ADR-0153). Part of the
csvkit port behind `snip csv`. The entry point is `CsvsqlTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvsql.py` and `csvkit/cli.py` (`run`, `_open_input_file`,
`get_column_types`), with agate 1.14.2's `table/from_csv.py` and `Table.__len__`, all MIT (see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`). `DIALECTS` is SQLAlchemy 2.1.10's `dialects.__all__` (MIT, BL-336). No
csvkit binary runs in a lane (ADR-0066), so every pinned output is a unit test citing the source line or
csvkit's own `tests/test_utilities/test_csvsql.py`.

## Parts

- `CsvsqlArguments`: the parser (`override_flags = ['f']`, so `-l`, `--add-bom` and `--zero` stay; `FILE ...`
  with default `-`; `--query`, `--prefix` and `--engine-option` use argparse's `append`) and `FindArgumentError`,
  `main`'s `argparser.error` checks in csvkit's order.
- `CsvsqlOptions`: what `main` reads, after lines 115-117 (`--query` without a non-empty `--db` connects to
  `sqlite:///:memory:` and turns `--insert` on). Python truthiness: an empty `--db`, `--tables`,
  `--unique-constraint`, `--before-insert` or `--after-insert`, and `--chunk-size 0`, count as absent.
- `CsvsqlInputs`: every `FILE` opened lazily; standard input is one object, so only the first `-` reads it and
  each later `-` is read at end of file (agate then warns that sniffing failed, as csvkit does).
- `CsvsqlTableReader`: `agate.Table.from_csv` with csvsql's arguments (ADR-0151).
- `CsvsqlTool`: argparse (exit 2), the BOM, the terminal check, the checks (exit 2), the opens, then either the
  connection runner or the statements. A table with no rows prints nothing (`if table:`). Table names come from
  `Snip.Csvkit.Agatesql`'s `CsvsqlTableNames`, the text from its `AgateSqlCreateStatement`.
- `IConnectionRunner` and `CsvsqlConnectionRun`: the connection branch's seam. `Execution/` holds it:
  `DatabaseConnectionRunner` (lines 146-267: connect, load each table between `--before-insert` and `--after-insert`, query,
  commit) and `CsvsqlQueries` (`--query`: SQL or a file's name, all but the last result dropped). The connection, its errors and
  the CSV of a result are `Snip.Csvkit.Sqlite`'s `Connections/` (ADR-0179, ADR-0181), shared with sql2csv.

## What a failed run leaves in the database

**There is one commit, after the last query. Never add another.** A failed run undoes every row it inserted, changed or
deleted. As in csvkit, a CREATE or DROP that ran before the first INSERT was committed by itself (ADR-0171) and stays: the
first input's table is there, empty, and with `--overwrite` its old rows are gone. `DatabaseConnectionRunnerTests` pins each case.

## Known gaps

- An error part-way through a query prints none of its rows, and one in a later row of an earlier query is reported (BL-500).
- The error of a file that is no database has no `[SQL: ...]` line and comes before any CSV file is read (BL-504); csvkit finds it at the first statement.
- A write runs the triggers of its table or view, and is refused when Snip cannot run one of them (ADR-0429). A database with a damaged trigger or `sqlite_stat` table, or a
  view the Sql library cannot run, can be queried but not changed.
- `--dialect` accepts all five of csvkit's choices, but `Snip.Csvkit.Agatesql` registers only `mysql`,
  `postgresql` and `sqlite` (and the default) until BL-329 lands; `mssql` and `oracle` end in `NoSuchModuleError` (exit 1).
- csvkit's Windows glob expansion of arguments (`_expand_args`) is BL-224's.

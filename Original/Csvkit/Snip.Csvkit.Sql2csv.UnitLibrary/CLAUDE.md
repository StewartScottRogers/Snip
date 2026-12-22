# Snip.Csvkit.Sql2csv.UnitLibrary

csvkit 2.2.0's sql2csv: runs one SQL statement on a sqlite database and writes its rows as CSV. Part of the csvkit port
behind `snip csv`. The entry point is `Sql2csvTool.Run(arguments, standardInput, standardOutput, standardError)`, returning
the exit code. `snip csv sql2csv` reaches it only once BL-335 wires it in.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/sql2csv.py` and `csvkit/cli.py` (MIT, see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`). No csvkit binary runs in a lane (ADR-0066), so every pinned output is a unit test that
cites its source.

## Parts

- `Sql2csvArguments`: the parser. Only `-v`, `-l` and `-V` are common options; `-e` (default `utf-8`, `PYTHONIOENCODING` not
  read) and `-H` are sql2csv's own.
- `Sql2csvTool`: argparse and the terminal check (exit 2), connect, read the query, check `--execution-option`, run, write.
- The database, its errors and the CSV of a result are `Snip.Csvkit.Sqlite`'s `Connections/` (ADR-0179), shared with csvsql.

## Rules

- **sql2csv never commits.** `DatabaseConnection.Close` undoes an INSERT, UPDATE or DELETE and keeps a CREATE or DROP, as
  Python's `sqlite3` does. Never add a commit.
- The connection opens before the query is read, so a database file that does not exist is created even when `FILE` is missing.
- The query is one statement; a second is `You can only execute one statement at a time.`

## Known gaps

- An error SQLite raises part-way through the rows (`abs()` of the smallest integer in row 3) ends csvkit's output after the
  rows before it, and its message has no `[SQL: ...]` line. Snip runs the whole query first: no rows, and the line is there.
- A file that is no database is `OperationalError` here and `DatabaseError` in csvkit: `PythonSqliteErrorClass` has no such class.
- `isolation_level AUTOCOMMIT` is refused until BL-494.

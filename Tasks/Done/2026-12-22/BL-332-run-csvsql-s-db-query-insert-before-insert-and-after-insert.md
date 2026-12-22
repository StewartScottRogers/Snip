---
id: BL-332
title: Run csvsql's --db, --query, --insert, --before-insert and --after-insert
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-331, BL-330, BL-326, BL-448, BL-456]
touches: [Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/Snip.Csvkit.Csvsql.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CsvsqlTool.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CsvsqlConnectionRun.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/CsvsqlToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/CsvsqlRunner.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/NotYetPortedConnectionRunnerTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Snip.Csvkit.Csvsql.UnitTests.csproj, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-332 — Run csvsql's --db, --query, --insert, --before-insert and --after-insert

## Goal

Execution/ runs csvsql with a connection: --query without --db uses in-memory sqlite and turns --insert on; tables are loaded through Agatesql (BL-330), --before-insert, --query and --after-insert statements run split on --sql-delimiter, and the last result's rows are printed as CSV.

## Context

Source: csvkit 2.2.0 csvsql.py (_failsafe_main's connection branch, the query file-or-text rule, transaction commit, the AttributeError when every query is blank, the --engine-option parsing) and cli.py. Implements the IConnectionRunner interface BL-331 declares; the connection comes from BL-326. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests run `csvsql --query 'select ...'` on a fixture CSV and pin the CSV output bytes (headers, values, NULL as empty, types as agate formats them).
- [x] Unit tests pin --insert --db sqlite:///file with the file seam, --before-insert, --after-insert, --prefix, --chunk-size, --overwrite and --no-create.
- [x] Unit tests pin --query given a file name versus text, several --query values (only the last result printed), a blank query, and --sql-delimiter.
- [x] Unit tests pin an engine ImportError / non-sqlite scheme and a SQL error each ending in csvkit's exception line (`<Type>: <message>`) and exit 1.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.IO, System.Text; the engine is Snip.Csvkit.Sql through Snip.Csvkit.Sqlite.

- `touches` widened to the project files, CLAUDE.md and the tests of NotYetPortedConnectionRunner, which this task removes; no task in Doing touches them.
- From BL-326: connect with `DatabaseConnection.Open(url, engineOptions, clock, new DiskSqliteFileStore())` in Snip.Csvkit.Sqlite (`Connections/README.md`, ADR-0179), with the `--engine-option` pairs as written; then `connection.Session`; then `connection.Close()` in a `finally`, or nothing reaches the file. `Open` throws `PythonException` ready for csvkit's handler (ImportError, ArgumentError, TypeError, OperationalError ...); a bare `SqlException` from `Open` (`file is not a database`) is what SQLAlchemy raises at the first statement, so word it with that statement (BL-456); one from `Close` (`cannot save database ...`) is Snip's own. Call `Session.Commit()` where csvsql calls `transaction.commit()`: `Close` rolls back the rest. Open it before the CSV files are read, as csvsql.py does.
- Commit order, from csvsql.py: one `transaction.commit()` after the last query (line 267), nothing else. So a failed run undoes every row, and keeps a CREATE or DROP that ran before the first INSERT, which Python's `sqlite3` commits by itself (ADR-0171): after a failure the first input's table is there and empty, and with `--overwrite` its old rows are lost, as in csvkit. `DatabaseConnectionRunnerTests` pins each case.
- Checked with the sqlite3 3.50.4 shell on real files: a two-table load and a 5000-row load with a UNIQUE constraint and `--chunk-size` pass `PRAGMA integrity_check` and hold the same rows and rowids as the shell's own load; a failed insert half-way, a failed second load and a plain query (one of them on a file with a view) leave the file's SHA-256 as it was.
- A file `--query` names is read as UTF-8 on every platform, as csvgrep's `-f` is (ADR-0120).
- Not as csvkit yet: BL-499, BL-500 (`Snip.Csvkit.Csvsql.UnitLibrary/CLAUDE.md`, Known gaps). `snip csv csvsql` still answers through NotYetPorted: BL-335 wires it in.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 5a730ebe 31e18185 796e65bc 9d914136 f8e0fa2e.
- 2026-12-22: Doing -> Done. csvsql loads tables into a sqlite database and runs SQL on it, committing once at the end; snip csv reaches it once BL-335 lands

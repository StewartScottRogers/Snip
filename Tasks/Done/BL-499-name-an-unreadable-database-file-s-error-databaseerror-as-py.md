---
id: BL-499
title: Name an unreadable database file's error DatabaseError as Python's sqlite3 does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-333, BL-459]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/PythonSqliteErrorClass.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Errors, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Errors, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading/SqliteErrors.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteDatabaseReaderTests.cs, Original/Csvkit/Snip.Csvkit.Sql2csv.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sql2csv.UnitTests/Sql2csvToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteErrorsTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections/DatabaseConnectionUseTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution/DatabaseConnectionRunnerTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-499 — Name an unreadable database file's error DatabaseError as Python's sqlite3 does

## Goal

A `--db` file that is no database, or a damaged one, ends csvsql and sql2csv in `DatabaseError: (sqlite3.DatabaseError) ...`, as csvkit's does, not `OperationalError`.

## Context

Found by BL-333. CPython 3.14 `Modules/_sqlite/util.c` `get_exception_class` gives `SQLITE_NOTADB` (`file is not a database`) and `SQLITE_CORRUPT` (`database disk image is malformed`, `malformed database schema (...)`) as `DatabaseError`; `PythonSqliteErrorClass` has no such member, so `SqliteErrors` makes them `OperationalError`. SQLAlchemy 2.1.10's `exc.py` gives `DatabaseError` its own link code: read it there. csvsql's error also lacks the first statement's `[SQL: ...]` line (`DatabaseConnectionRunner.Connect`), which is the first `--before-insert` piece, a `PRAGMA main.table_info(...)` with `--overwrite` or `--create-if-not-exists`, the CREATE TABLE, the INSERT or the first query. Update the known gaps in the CLAUDE.md of Snip.Csvkit.Sql2csv and Snip.Csvkit.Csvsql.

## Acceptance criteria

- [x] Unit tests pin the class of each `SqliteErrors` message, and SQLAlchemy's text with its link for `DatabaseError`.
- [x] A sql2csv unit test pins the line for a file that is no database.
- [x] Each library changed and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- `touches` widened to the tests that pinned the old class; no task in Doing touches them.
- Read at the pinned tags: CPython v3.14.0 `get_exception_class` (CORRUPT by name, NOTADB by default) and SQLAlchemy 2.1.10 `exc.py` line 834 (`4xp6`).
- The missing `[SQL: ...]` line of csvsql's error is BL-504: it needs the error held back until the first statement runs.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0768414a 089e1b07 47968052.
- 2026-12-22: Doing -> Done. a file that is no database, or a damaged one, ends csvsql and sql2csv in DatabaseError

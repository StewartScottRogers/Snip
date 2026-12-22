---
id: BL-448
title: Give SqlException the sqlite3 exception class Python raises
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/SqlException.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowIds.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/SqlExceptionTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/PythonSqliteErrorClass.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlLimitClause.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlCreateIndexRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar/SqlScalarArguments.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-448 — Give SqlException the sqlite3 exception class Python raises

## Goal

A `SqlException` says which `sqlite3` exception class Python raises for it (`OperationalError`, `IntegrityError`, `ProgrammingError`, ...), so csvsql and sql2csv can print SQLAlchemy's `(sqlite3.IntegrityError) UNIQUE constraint failed: t.a`.

## Context

Found by BL-323. csvkit's error line names the exception's class, and SQLAlchemy's text starts with the driver's. CPython v3.14.0 `Modules/_sqlite/util.c` maps SQLite's result code to a class (PSF licence, ADR-0079 and ADR-0171); `SqlSession`'s own two messages (`You can only execute one statement at a time.`, `Incorrect number of bindings supplied. ...`) are ProgrammingError in `statement.c` and `cursor.c`. Today every error is a bare `SqlException`, documented as an OperationalError.

## Acceptance criteria

- [x] Unit tests pin the class of a syntax error, a missing table, NOT NULL, UNIQUE and CHECK failures, `datatype mismatch`, a second statement and a missing binding, each citing the CPython function.
- [x] The messages themselves are unchanged.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

`touches` widened to every place that raises an error whose class is not OperationalError (LIMIT mismatch, UNIQUE index
over repeated keys, value past the length limit) and to the new enum `PythonSqliteErrorClass`; no task in Doing held them.
The result codes were read off the sqlite3 3.50.4 shell, which prints them after the message, and mapped by
`get_exception_class`.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0b76aaa8 32d02a5e f8e0fa2e.
- 2026-12-22: Doing -> Done. SqlException.PythonClass names the sqlite3 class Python raises

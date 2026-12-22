---
id: BL-323
title: Add SqlSession: run SQL text and return rows, as exec_driver_sql does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-320, BL-321, BL-322, BL-317, BL-318, BL-319]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-323 — Add SqlSession: run SQL text and return rows, as exec_driver_sql does

## Goal

Session/ exposes SqlSession: `Execute(string sql)` parses and runs one statement and returns a SqlResult (column names, rows of SqlValue, ReturnsRows, rows affected), with an open transaction state, a table-loading API for csvsql (create table from a column list, bulk insert rows) and an ITableSource over its catalogue.

## Context

The facade csvsql and sql2csv call in place of SQLAlchemy's `connection.exec_driver_sql`. csvkit splits --query text on --sql-delimiter itself and runs each non-blank piece (csvsql.py), so one Execute is one statement. The engine's other tasks are done; this one composes them and nothing else. Source: csvkit 2.2.0 csvsql.py and sql2csv.py for how results are consumed. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests run `CREATE TABLE`, `INSERT` and `SELECT` through one session and read the rows and column names back.
- [x] Unit tests pin ReturnsRows false for DDL/DML and true for SELECT, including a SELECT with zero rows.
- [x] Unit tests pin a SqlException from any stage reaching the caller unchanged.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

- Touches gained Documentation/Planning/Decisions for ADR-0171 (new file) and its index row; no task in Doing holds them.
- Surface: `Execute`, `CreateTable`, `InsertRows`, `Commit`, `Rollback`, `IsInTransaction`, `Catalogue`; rules in Session/README.md and ADR-0171.
- BL-435: `SqlSession.NewStatementExecutor` is the one place the clock is read, into `StatementTime`.
- Follow-ups filed: SELECT of rowid, the catalogue listing for sqlite_schema (BL-325 waits on it), and exception classes (BL-332 and BL-333 wait on it).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-21: Backlog -> Doing. Criteria at claim: ef565f12 55409444 430b62aa f8e0fa2e.
- 2026-12-21: Doing -> Done. SqlSession runs one SQL statement per Execute, returns its rows, loads tables, and keeps transactions as CPython's sqlite3 does

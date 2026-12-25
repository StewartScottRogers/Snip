---
id: BL-494
title: Commit each statement for isolation_level AUTOCOMMIT in csvkit's database connections
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-326, BL-448]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-494 — Commit each statement for isolation_level AUTOCOMMIT in csvkit's database connections

## Goal

`--engine-option isolation_level AUTOCOMMIT` on a sqlite URL commits each statement as it runs, as CPython's `sqlite3` does with `isolation_level = None`.

## Context

Found by BL-326, which refuses it (`NotImplementedError: Snip does not support the isolation_level AUTOCOMMIT`, `EngineOptions.RequireIsolationLevel`). It is how a user makes `sql2csv` keep an INSERT, since sql2csv never commits. SQLAlchemy 2.1.10 `dialects/sqlite/pysqlite.py` `set_isolation_level` sets `isolation_level = None`, so `sqlite3` opens no transaction of its own; one the SQL opens with BEGIN still waits for its COMMIT. Committing in `DatabaseConnection.Close` would be wrong for that BEGIN, so `SqlSession` must be told not to open transactions (ADR-0171). sql2csv's `--execution-option isolation_level AUTOCOMMIT` (BL-333) needs the same switch.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: refused with a message, and only for a program that writes through sql2csv. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin that with AUTOCOMMIT an INSERT and `InsertRows` leave no transaction open, that ROLLBACK then fails as SQLite's does, and that an explicit BEGIN without COMMIT is rolled back by `Close`.
- A unit test pins that a database file opened with AUTOCOMMIT holds an inserted row after `Close` with no `Commit`.
- Each library changed and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): refused with a message, and only for a program that writes through sql2csv.

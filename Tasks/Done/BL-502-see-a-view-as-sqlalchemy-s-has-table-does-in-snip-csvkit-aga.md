---
id: BL-502
title: See a view as SQLAlchemy's has_table does in Snip.Csvkit.Agatesql's table loader
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-459]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Loading, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Loading, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlCoreRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlSelectEnvironment.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlStatementContext.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlTablesAndViews.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlTablesAndViewsTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session/SqlSessionTests.cs, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/Execution/DatabaseConnectionRunnerTests.cs, Documentation/Planning/Decisions/ADR-0303-csvkit-sql-compiles-a-view-by-running-its-select-over-one-row-of-nulls.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-502 — See a view as SQLAlchemy's has_table does in Snip.Csvkit.Agatesql's table loader

## Goal

`AgateSqlTableLoader.HasTable` answers for a view as SQLAlchemy 2.1.10's `has_table` does on SQLite.

## Context

Found by BL-459, which made sessions hold views. `HasTable` (`Loading/AgateSqlTableLoader.cs`) asks `SqlCatalogue.TryFindTable`, which finds tables only, so with `--create-if-not-exists` a view of the table's name leads to CREATE TABLE and its error `view v already exists`. Read what `has_table` and `DROP TABLE` with `--overwrite` do for a view in SQLAlchemy's source (MIT, already recorded) before changing it. The catalogue may need a public way to ask for a table or view.

## Acceptance criteria

- [x] Unit tests pin `--create-if-not-exists` and `--overwrite` on a name that is a view's, citing the SQLAlchemy lines.
- [x] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- `has_table` is `PRAGMA table_info`, which lists a view's columns, in `main` then `temp`. So `--create-if-not-exists` skips
  CREATE TABLE and the INSERT fails (`cannot modify v because it is a view`); `--overwrite` fails at DROP TABLE (`use DROP
  VIEW to delete view v`). A view that does not compile is the PRAGMA's own error, before anything is dropped or created.
  Measured from csvsql 2.2.0 in the upstream container and the sqlite3 3.50.4 shell.
- `touches` widened: asking the PRAGMA's question needs a view compiled without reading its rows (ADR-0303), which is the
  Sql library's session and executors, not `SqlCatalogue.cs`. No task in Doing names those files.
- Known difference: a view whose SELECT raises an error from constants alone gives that error where SQLite compiles it.
- 52 command lines run through csvsql 2.2.0 and `snip csv csvsql` on the same files: 48 alike. The rest: that difference, an INSTEAD OF
  trigger (BL-738) and ATTACH twice (BL-739).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 78505f3c 5f9da278.
- 2026-12-23: Doing -> Done. csvsql sees a view of the table's name as SQLAlchemy's has_table does, a broken view's error included.

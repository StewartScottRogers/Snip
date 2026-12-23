---
id: BL-739
title: Answer DROP TRIGGER, and refuse writes to a table whose trigger Snip does not run, in snip csv's sqlite session
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-473]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session/README.md, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitAiHelp.cs, Documentation/Product/Upstreams/Csvkit.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-739 — Answer DROP TRIGGER, and refuse writes to a table whose trigger Snip does not run, in snip csv's sqlite session

## Goal

`DROP TRIGGER` on a trigger the database file holds removes it from the saved file, and a statement that writes to a table with a
trigger fails when it runs, instead of when the file is saved or not at all.

## Context

Found by BL-473 (ADR-0299). `SqliteKeptObjects` keeps a file's triggers beside the session, which does not know of them:

- `DROP TRIGGER IF EXISTS r` succeeds and changes nothing, so a later save keeps the trigger. `DROP TRIGGER r` says `no such
  trigger: r`.
- A write to a table with a trigger that leaves the same rows (`UPDATE t SET a = a`, or an INSERT deleted again) with no other
  change saves nothing and says nothing, although SQLite would have run the trigger.
- A write that was rolled back makes a later save of another change fail.

Start at `SqlDropRun`, `SqlCatalogue` and `SqliteTrigger.MayHaveBeenDue`. The catalogue could be told the names of a file's triggers and
their tables. Running triggers is not part of this. Oracle: the sqlite3 3.50.4 shell; no SQLite source is read.

## Acceptance criteria

- [x] Unit tests pin that `DROP TRIGGER` and `DROP TRIGGER IF EXISTS` remove a file's trigger from the saved file, and that a rollback brings it back.
- [x] Unit tests pin that INSERT, UPDATE and DELETE that change a row of a table with a trigger fail with a message that names both, and that a query and an UPDATE that matches no row do not.
- [x] A unit test pins that a rolled-back write does not keep a later change to another table from being saved.
- [x] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

- Filed BL-759: the same silent DROP for a view that was not loaded.
- Decision: ADR-0311. The catalogue holds a file's triggers (`SqlTrigger`, `SqlTableOrView.Triggers`) and `SqlTable.RequireNoTrigger` refuses.
- `touches` widened: `DatabaseConnectionTests` pinned the refusal at the save, and the rest is documents and help that said what
  a trigger keeps from working. No other task in Doing named them.
- A write is refused whatever the trigger's event, UPDATE OF columns or WHEN clause, as ADR-0299 had it; BL-747 can be exact.
- Checked against the sqlite3 3.50.4 shell: `snip csv csvsql --db --query` and the shell on copies of one UTF-8 database with five
  triggers and `sqlite_stat1`. For 17 inputs that write no row of a table while it has a trigger (DROP TRIGGER, TABLE and VIEW, rollbacks, savepoints,
  statements with no row) the schema, the rows of the six tables, `sqlite_stat1` and `integrity_check` were the same; for the 3 of them that name no trigger or one
  that is not there the file kept its bytes. 9 writes to a table with a trigger gave the new message, one to a view gave its old one, and `ALTER TABLE` is a syntax error, each with the
  file's bytes unchanged; so was `csvsql --insert`. `no such trigger: nope` and `temp.r` are the shell's text.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 854ad30a 5902ca2c f870ced7 48b72923.
- 2026-12-23: Doing -> Done. DROP TRIGGER removes a file's trigger, and a write to a table with a trigger fails as the statement runs.

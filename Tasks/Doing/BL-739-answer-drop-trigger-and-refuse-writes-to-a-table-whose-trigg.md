---
id: BL-739
title: Answer DROP TRIGGER, and refuse writes to a table whose trigger Snip does not run, in snip csv's sqlite session
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-473]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing]
requirement: none
created: 2026-12-23
completed:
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

- [ ] Unit tests pin that `DROP TRIGGER` and `DROP TRIGGER IF EXISTS` remove a file's trigger from the saved file, and that a rollback brings it back.
- [ ] Unit tests pin that INSERT, UPDATE and DELETE that change a row of a table with a trigger fail with a message that names both, and that a query and an UPDATE that matches no row do not.
- [ ] A unit test pins that a rolled-back write does not keep a later change to another table from being saved.
- [ ] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 854ad30a 5902ca2c f870ced7 48b72923.

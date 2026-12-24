---
id: BL-726
title: Check in Snip.Csvkit.Sql's UPDATE only the constraints of the columns it sets
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-446, BL-458]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlRowWriterTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-726 — Check in Snip.Csvkit.Sql's UPDATE only the constraints of the columns it sets

## Goal

An UPDATE of a row that already breaks a constraint succeeds when it sets none of that constraint's columns, as in SQLite.

## Context

Found by BL-458 (ADR-0172); only a database file whose rows break their own constraints shows it. Observed with the sqlite3 3.50.4 shell on tables changed through `PRAGMA writable_schema`: with `t(a CHECK(a>5), b NOT NULL)` holding `(1, NULL)`, `UPDATE t SET a=8` succeeds and `UPDATE t SET b=b` is `NOT NULL constraint failed: t.b`; `UPDATE t SET b=9` succeeds though a breaks its CHECK; with two rows of one unique key a, `UPDATE t SET b=...` succeeds and `UPDATE t SET a=1` is `UNIQUE constraint failed: t.a`. `SqlRowWriter` checks every constraint for every UPDATE. Of two rows with one key, `INSERT OR REPLACE` deletes and an upsert updates the one with the larger rowid; `SqlUniqueIndex.FindConflict` gives the one added first.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a table whose rows already break its own constraints shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin each UPDATE above against the shell's answer, and an UPDATE of the rowid.
- A unit test pins which of two rows of one key `INSERT OR REPLACE` deletes and an upsert updates.
- ADR-0172 no longer lists the UPDATE difference.
- The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a table whose rows already break its own constraints shows it.

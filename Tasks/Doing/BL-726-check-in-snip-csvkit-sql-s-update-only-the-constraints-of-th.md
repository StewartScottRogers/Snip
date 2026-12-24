---
id: BL-726
title: Take the row with the larger rowid of two with one unique key in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-446, BL-458]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlRowWriterTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-726 — Take the row with the larger rowid of two with one unique key in Snip.Csvkit.Sql

## Goal

Of two rows with one unique key, `INSERT OR REPLACE` deletes and an upsert updates the one with the larger rowid, as in SQLite.

## Context

Found by BL-458 (ADR-0172); only a database file whose rows break their own constraints shows it. Observed with the sqlite3 3.50.4 shell on tables changed through `PRAGMA writable_schema`: with `t(a CHECK(a>5), b NOT NULL)` holding `(1, NULL)`, `UPDATE t SET a=8` succeeds and `UPDATE t SET b=b` is `NOT NULL constraint failed: t.b`; `UPDATE t SET b=9` succeeds though a breaks its CHECK; with two rows of one unique key a, `UPDATE t SET b=...` succeeds and `UPDATE t SET a=1` is `UNIQUE constraint failed: t.a`. `SqlRowWriter` checks every constraint for every UPDATE. Of two rows with one key, `INSERT OR REPLACE` deletes and an upsert updates the one with the larger rowid; `SqlUniqueIndex.FindConflict` gives the one added first.

## Acceptance criteria

- [ ] A unit test pins which of two rows of one key `INSERT OR REPLACE` deletes and an upsert updates.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: it can delete or overwrite another row of the user's database file than SQLite does, without a message. Narrowed to that: the other half, an UPDATE refused because the row already breaks a constraint it does not set, fails the rule and is a line in `KnownDifferences.txt`.
- 2026-12-24 (BL-725): `SqlUniqueIndex.FindConflict` now gives the row with the smallest rowid, not the one added first, from a sorted set for each key.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 1887b35f f8e0fa2e.

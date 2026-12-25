---
id: BL-726
title: Take the row with the larger rowid of two with one unique key in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-446, BL-458]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlUniqueIndexTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteWithoutRowIdTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing/SqliteDatabaseFileTests.cs, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-726 — Take the row with the larger rowid of two with one unique key in Snip.Csvkit.Sql

## Goal

Of two rows with one unique key, `INSERT OR REPLACE` deletes and an upsert updates the one with the larger rowid, as in SQLite.

## Context

Found by BL-458 (ADR-0172); only a database file whose rows break their own constraints shows it. Observed with the sqlite3 3.50.4 shell on tables changed through `PRAGMA writable_schema`: with `t(a CHECK(a>5), b NOT NULL)` holding `(1, NULL)`, `UPDATE t SET a=8` succeeds and `UPDATE t SET b=b` is `NOT NULL constraint failed: t.b`; `UPDATE t SET b=9` succeeds though a breaks its CHECK; with two rows of one unique key a, `UPDATE t SET b=...` succeeds and `UPDATE t SET a=1` is `UNIQUE constraint failed: t.a`. `SqlRowWriter` checks every constraint for every UPDATE. Of two rows with one key, `INSERT OR REPLACE` deletes and an upsert updates the one with the larger rowid; `SqlUniqueIndex.FindConflict` gives the one added first.

## Acceptance criteria

- [x] A unit test pins which of two rows of one key `INSERT OR REPLACE` deletes and an upsert updates.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: it can delete or overwrite another row of the user's database file than SQLite does, without a message. Narrowed to that: the other half, an UPDATE refused because the row already breaks a constraint it does not set, fails the rule and is a line in `KnownDifferences.txt`.
- 2026-12-24 (BL-725): `SqlUniqueIndex.FindConflict` now gives the row with the smallest rowid, not the one added first, from a sorted set for each key.
- 2026-12-24: `touches` changed: `SqlRowWriter` and its tests needed no change, as only a loaded file can hold two rows of one key; the save, WITHOUT ROWID and index tests and ADR-0172 did.
- Measured for two rows (Context). Concluded from it, not measured: of three or more rows of one key, still only the one with the largest rowid is deleted or updated and the others stay; negative rowids count as numbers; UPDATE OR REPLACE picks as INSERT does; each UNIQUE index picks its own row, after the rows an earlier check deleted are gone. `lang_conflict.html` says REPLACE deletes the pre-existing rows that cause the violation, which for two rows of one key is not what was observed; the observation wins. `lang_upsert.html` says DO UPDATE acts on the single row that experienced the error.
- A WITHOUT ROWID table has no rowids: the row later in the table's order when it was read is taken, also concluded. With a DESC key SQLite might take the other one.
- An upsert that sets none of the key's columns still fails with the UNIQUE error, as the UPDATE is held to every constraint. The same cause makes UPDATE OR REPLACE delete the other row without a message, so it is BL-946.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 1887b35f f8e0fa2e.
- 2026-12-24: Doing -> Done. INSERT OR REPLACE deletes and an upsert updates the row with the larger rowid of those with one unique key; BL-946 has what an UPDATE of other columns does to them.

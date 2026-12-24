---
id: BL-946
title: Keep an UPDATE of other columns from deleting a row that shares a unique key in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-726]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowAssignments.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowChange.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueConstraint.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUpdateRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUpdateFromRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUpsertAction.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlRowWriterTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlIndexKeys.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlIndexParts.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlInsertRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlUniqueIndexTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteWithoutRowIdTests.cs, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-946 — Keep an UPDATE of other columns from deleting a row that shares a unique key in Snip.Csvkit.Sql

## Goal

An UPDATE, or an upsert's DO UPDATE, that sets no column of a UNIQUE key checks that key for no conflict, so it neither deletes, skips nor refuses a row for it, as in SQLite.

## Context

Found by BL-726 (ADR-0172); only a database file whose rows already share a unique key shows it. Lost data, without a message: with `t(a UNIQUE, b)` holding `(1, 'x')` and `(1, 'y')`, `UPDATE OR REPLACE t SET b='q' WHERE rowid=2` deletes row 1 in Snip (run on 2026-12-24), and so does a plain UPDATE when a is `UNIQUE ON CONFLICT REPLACE`; `UPDATE OR IGNORE` skips the row, and `INSERT ... ON CONFLICT(a) DO UPDATE SET b=excluded.b` is `UNIQUE constraint failed: t.a`. Observed with the sqlite3 3.50.4 shell (BL-726): an UPDATE that sets only b succeeds there and `UPDATE t SET a=1` fails, so the columns set decide, not whether the key changes.

`SqlRowWriter` checks every constraint for every UPDATE. An index's columns are those of its terms, of an expression and of a partial index's WHERE, and those a generated column among them is computed from. What SQLite checks when only the rowid is set was not measured.

## Acceptance criteria

- [x] Unit tests on a file with two rows of one unique key pin that UPDATE, UPDATE OR REPLACE, UPDATE OR IGNORE, UPDATE under a column's own ON CONFLICT REPLACE, and an upsert's DO UPDATE change only the row they name when they set none of the key's columns.
- [x] Unit tests pin that an UPDATE is still held to a key when it sets a column of the key, one that an indexed expression or a partial index's WHERE reads, or one that a generated column of the key is computed from.
- [x] The UPDATE line of `KnownDifferences.txt` (ADR-0172) says only what still differs.
- [x] `Snip.Csvkit.Sql.UnitLibrary` and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- `touches` widened: the index itself knows which columns its key depends on (`SqlIndexKeys`, `SqlIndexParts`, `SqlUniqueIndex` and its tests), an INSERT calls the writer without a change (`SqlInsertRun`), the WITHOUT ROWID cases are tested beside that table's others, and ADR-0172 holds the rule. No other task in Doing names them.
- Observed on 2026-12-24 with SQLite 3.53.4, the library Windows itself ships (nothing installed), on files made through `PRAGMA writable_schema`: every criterion's statement; and what was not measured before, that setting the rowid, its INTEGER PRIMARY KEY or a WITHOUT ROWID table's PRIMARY KEY holds the row to every unique key, also when it is set to the value it has. The pinned 3.50.4 was not run; BL-726 observed the plain key with it. No SQLite source was read.
- Not measured, Snip's own: a key column that writing the row changes though it is not set (a NULL that REPLACE gives its DEFAULT, a STORED value the file had wrong) counts as set, as before, so that no second row gets the key.
- An UPDATE not held to a key evaluates no index expression, so it works while the expression fails for a stored row; a save still fails.
- Disagrees with BL-726: with 3.53.4, of two rows of one key `INSERT OR REPLACE` deletes and an upsert updates the one with the smaller rowid; BL-726 observed the larger with 3.50.4. Not changed here.
- That NULL's DEFAULT can still delete another row under UPDATE OR REPLACE, as NOT NULL is checked for every column: BL-947.
- Snip takes a subquery in a partial index's WHERE, where SQLite's documentation allows none; such a key counts as depending on every column.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 269f799b c368886a d3abd86d f50da238.
- 2026-12-24: Doing -> Done. An UPDATE or upsert that sets nothing a unique key depends on is not held to it, so it deletes, skips and refuses no row.

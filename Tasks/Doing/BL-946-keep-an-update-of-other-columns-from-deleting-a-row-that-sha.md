---
id: BL-946
title: Keep an UPDATE of other columns from deleting a row that shares a unique key in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-726]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowAssignments.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowChange.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueConstraint.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUpdateRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUpdateFromRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUpsertAction.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlRowWriterTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed:
---
# BL-946 — Keep an UPDATE of other columns from deleting a row that shares a unique key in Snip.Csvkit.Sql

## Goal

An UPDATE, or an upsert's DO UPDATE, that sets no column of a UNIQUE key checks that key for no conflict, so it neither deletes, skips nor refuses a row for it, as in SQLite.

## Context

Found by BL-726 (ADR-0172); only a database file whose rows already share a unique key shows it. Lost data, without a message: with `t(a UNIQUE, b)` holding `(1, 'x')` and `(1, 'y')`, `UPDATE OR REPLACE t SET b='q' WHERE rowid=2` deletes row 1 in Snip (run on 2026-12-24), and so does a plain UPDATE when a is `UNIQUE ON CONFLICT REPLACE`; `UPDATE OR IGNORE` skips the row, and `INSERT ... ON CONFLICT(a) DO UPDATE SET b=excluded.b` is `UNIQUE constraint failed: t.a`. Observed with the sqlite3 3.50.4 shell (BL-726): an UPDATE that sets only b succeeds there and `UPDATE t SET a=1` fails, so the columns set decide, not whether the key changes.

`SqlRowWriter` checks every constraint for every UPDATE. An index's columns are those of its terms, of an expression and of a partial index's WHERE, and those a generated column among them is computed from. What SQLite checks when only the rowid is set was not measured.

## Acceptance criteria

- [ ] Unit tests on a file with two rows of one unique key pin that UPDATE, UPDATE OR REPLACE, UPDATE OR IGNORE, UPDATE under a column's own ON CONFLICT REPLACE, and an upsert's DO UPDATE change only the row they name when they set none of the key's columns.
- [ ] Unit tests pin that an UPDATE is still held to a key when it sets a column of the key, one that an indexed expression or a partial index's WHERE reads, or one that a generated column of the key is computed from.
- [ ] The UPDATE line of `KnownDifferences.txt` (ADR-0172) says only what still differs.
- [ ] `Snip.Csvkit.Sql.UnitLibrary` and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 269f799b c368886a d3abd86d f50da238.

---
id: BL-446
title: Read rowid, oid and _rowid_ in Snip.Csvkit.Sql's SELECT
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-446 — Read rowid, oid and _rowid_ in Snip.Csvkit.Sql's SELECT

## Goal

`SELECT rowid`, `oid` and `_rowid_` read a table's rowid wherever a SELECT may name a column, unless a column has that name.

## Context

Found by BL-323: `CREATE TABLE t(a); SELECT rowid, a FROM t` is `no such column: rowid` here, while UPDATE and DELETE read it (`Execution/Statements/SqlTableRowScope.cs`). `Execution/Select/SqlTableContents` carries no rowids; `Execution/Statements/SqlTable.Contents` builds it. Pages: `rowidtable.html`, `lang_createtable.html` section 5. Oracle: the sqlite3 3.50.4 shell (Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md); no SQLite source is read.

## Acceptance criteria

- [x] Unit tests, observed from the pinned shell, pin `rowid`, `oid` and `_rowid_` bare and qualified by table in the result columns, WHERE and ORDER BY, and the result column's name with and without an INTEGER PRIMARY KEY.
- [x] Unit tests pin a real column named `rowid` winning, `*` leaving the rowid out, and the shell's answer for `rowid` of a subquery and of a join of two tables.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- `touches` widened (no task in Doing touches csvkit): UPDATE FROM and a compound's ORDER BY read names through the same relation, and README named both as gaps; `sqlite_schema` has rowids too; Snip.Csvkit.Sqlite.UnitTests read rowids through an UPDATE for want of this; csvsql has the end to end tests.
- Design: `SqlRelation.Find` tries columns, then the rowid. An INTEGER PRIMARY KEY is read in its place; else the scan puts the rowid after the table's last value, only for a core that writes one of the three names (`SqlRowIdNames`).
- Measured against the build before, over 200,000 rows in memory: `SELECT *`, a WHERE, a GROUP BY and an ORDER BY allocate the same to 0.01 MiB; correlated subqueries and `IN table` at most 0.4% more; times are within the noise of a loaded PC.
- About 250 queries were compared with the pinned shell. Differences left are BL-695 (names in ORDER BY, LIMIT and OFFSET) and ones README already lists (an aggregate of outer columns, the names of a parenthesized join on the right).

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 88a08ced 38fe60af f8e0fa2e.
- 2026-12-23: Doing -> Done. SELECT, UPDATE FROM and a compound's ORDER BY read rowid, oid and _rowid_ as the pinned shell does.

---
id: BL-446
title: Read rowid, oid and _rowid_ in Snip.Csvkit.Sql's SELECT
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlTable.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select]
requirement: none
created: 2026-12-21
completed:
---
# BL-446 — Read rowid, oid and _rowid_ in Snip.Csvkit.Sql's SELECT

## Goal

`SELECT rowid`, `oid` and `_rowid_` read a table's rowid wherever a SELECT may name a column, unless a column has that name.

## Context

Found by BL-323: `CREATE TABLE t(a); SELECT rowid, a FROM t` is `no such column: rowid` here, while UPDATE and DELETE read it (`Execution/Statements/SqlTableRowScope.cs`). `Execution/Select/SqlTableContents` carries no rowids; `Execution/Statements/SqlTable.Contents` builds it. Pages: `rowidtable.html`, `lang_createtable.html` section 5. Oracle: the sqlite3 3.50.4 shell (Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md); no SQLite source is read.

## Acceptance criteria

- [ ] Unit tests, observed from the pinned shell, pin `rowid`, `oid` and `_rowid_` bare and qualified by table in the result columns, WHERE and ORDER BY, and the result column's name with and without an INTEGER PRIMARY KEY.
- [ ] Unit tests pin a real column named `rowid` winning, `*` leaving the rowid out, and the shell's answer for `rowid` of a subquery and of a join of two tables.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

None.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 88a08ced 38fe60af f8e0fa2e.

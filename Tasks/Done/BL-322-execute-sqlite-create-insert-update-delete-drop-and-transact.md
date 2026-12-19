---
id: BL-322
title: Execute SQLite CREATE, INSERT, UPDATE, DELETE, DROP and transactions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-341, BL-342, BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Ast/Statements/SqlCheckColumnConstraint.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Ast/Statements/SqlCheckTableConstraint.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements/SqlStatementTerms.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements/SqlColumnConstraintParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements/SqlTableConstraintParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Ast/Statements/SqlStatementTreesTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Statements]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-322 — Execute SQLite CREATE, INSERT, UPDATE, DELETE, DROP and transactions

## Goal

Execution/Statements runs the DDL and DML statements against an in-memory catalogue: tables with declared types and affinity, PRIMARY KEY and rowid (INTEGER PRIMARY KEY alias, autoincrement values), NOT NULL, UNIQUE, DEFAULT, CHECK, INSERT [OR conflict], UPDATE, DELETE, DROP, CREATE INDEX (kept as metadata and uniqueness), BEGIN/COMMIT/ROLLBACK with a snapshot-based rollback.

## Context

Source: sqlite.org lang_createtable (constraints, rowid tables), lang_conflict, lang_insert, lang_transaction. agate-sql creates tables with sized VARCHAR, DECIMAL, DATE, TIMESTAMP, BOOLEAN, TIME columns (their affinity rules are in datatype3), so type names must resolve by the five affinity rules. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin each statement on small tables, citing the page, including rowid assignment and `INTEGER PRIMARY KEY`.
- [x] Unit tests pin constraint failures with SQLite's text (`NOT NULL constraint failed: t.c`, `UNIQUE constraint failed: t.c`, `table t already exists`, `no such table: t`).
- [x] Unit tests pin ROLLBACK restoring the catalogue and rows and COMMIT outside a transaction's error `cannot commit - no transaction is active`.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

- Touches widened (no task in Doing holds these files): SQLite names an unnamed CHECK by its condition as written
  (`CHECK constraint failed: c  <  10`), which the tree did not keep, so `SqlCheckColumnConstraint` and
  `SqlCheckTableConstraint` gained `Text` and the CHECK parsers fill it; the Ast and Parsing tests that build those records
  were updated. `Execution/README.md` gained a Statements section; the library CLAUDE.md was not grown.
- Design: `SqlCatalogue` (the `ITableSource`: tables and indexes of main and temp, an undo journal and the transaction
  state), `SqlStatementExecutor` (one runner per statement), `SqlRowWriter` (constraints in SQLite's order and conflict
  resolution), hashed unique keys (`SqlUniqueIndex`), `sqlite_sequence` as a real table. Rollback undoes through the
  journal rather than restoring a copied snapshot: the same result, at the cost of the changes rather than the database.
  Expected rows and messages were observed from the pinned 3.50.4 shell (scratchpad probes p1 to p9).
- Refused with `... is not supported yet`: WITHOUT ROWID, STRICT, generated columns, upsert, RETURNING, UPDATE FROM (a
  follow-up task is filed). Known differences recorded in `Execution/README.md`: AUTOINCREMENT inside a table PRIMARY KEY
  (not kept by the tree), SQLite's random rowid past the largest, the message of `SET (a) = (SELECT 1, 2)`.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 866648ff d41df22a 13e93926 f8e0fa2e.
- 2026-12-18: Doing -> Done. SqlStatementExecutor runs CREATE TABLE/INDEX, DROP, INSERT/REPLACE, UPDATE, DELETE and transactions over SqlCatalogue with SQLite's constraint messages; 100% covered

---
id: BL-322
title: Execute SQLite CREATE, INSERT, UPDATE, DELETE, DROP and transactions
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-341, BL-342, BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements]
requirement: none
created: 2026-12-18
completed:
---
# BL-322 — Execute SQLite CREATE, INSERT, UPDATE, DELETE, DROP and transactions

## Goal

Execution/Statements runs the DDL and DML statements against an in-memory catalogue: tables with declared types and affinity, PRIMARY KEY and rowid (INTEGER PRIMARY KEY alias, autoincrement values), NOT NULL, UNIQUE, DEFAULT, CHECK, INSERT [OR conflict], UPDATE, DELETE, DROP, CREATE INDEX (kept as metadata and uniqueness), BEGIN/COMMIT/ROLLBACK with a snapshot-based rollback.

## Context

Source: sqlite.org lang_createtable (constraints, rowid tables), lang_conflict, lang_insert, lang_transaction. agate-sql creates tables with sized VARCHAR, DECIMAL, DATE, TIMESTAMP, BOOLEAN, TIME columns (their affinity rules are in datatype3), so type names must resolve by the five affinity rules. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin each statement on small tables, citing the page, including rowid assignment and `INTEGER PRIMARY KEY`.
- [ ] Unit tests pin constraint failures with SQLite's text (`NOT NULL constraint failed: t.c`, `UNIQUE constraint failed: t.c`, `table t already exists`, `no such table: t`).
- [ ] Unit tests pin ROLLBACK restoring the catalogue and rows and COMMIT outside a transaction's error `cannot commit - no transaction is active`.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 866648ff d41df22a 13e93926 f8e0fa2e.

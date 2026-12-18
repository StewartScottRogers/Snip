---
id: BL-341
title: Parse SQLite's CREATE, INSERT, UPDATE, DELETE, DROP and transaction statements
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-339]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Statements]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-341 — Parse SQLite's CREATE, INSERT, UPDATE, DELETE, DROP and transaction statements

## Goal

Parsing/Statements parses CREATE TABLE (column definitions, type names, constraints, IF NOT EXISTS), CREATE INDEX, INSERT (VALUES, SELECT, DEFAULT VALUES, OR IGNORE/REPLACE prefixes), UPDATE, DELETE, DROP TABLE/INDEX, BEGIN, COMMIT and ROLLBACK into the tree.

## Context

csvsql --insert --prefix uses the INSERT OR forms; --before-insert/--after-insert and --query take arbitrary DDL and DML. Source: sqlite.org lang_createtable, lang_insert, lang_update, lang_delete, lang_droptable, lang_transaction. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests parse each statement form and compare the tree, including column and table constraints (PRIMARY KEY, NOT NULL, UNIQUE, DEFAULT, CHECK) and quoted names.
- [x] Malformed statements raise SqlException with SQLite's text, pinned by tests.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. Same hand-written parser style; do not edit the expression parser's files.

Delivered: `Parsing/Statements`, `SqlStatementParser.Parse(sql, clauses)` with one parser per statement or clause, behind `ISqlSelectClauseParser` (ParseSelect, ParseWith, ParseFrom), which BL-402 has `SqlSelectParser` implement. Error texts and the gaps in the 3.50.4 pages (DEFAULT forms, GENERATED in type names, table options, NULLS refusals, RETURNING table.*) were observed from the pinned 3.50.4 shell; decisions are in `Parsing/Statements/README.md`, linked from the library CLAUDE.md. `SqlDeclaredType.Of` gives the type SQLite keeps. INDEXED BY is refused as BL-340 refuses it. 355 tests; the library is at 100% line and branch coverage, complexity at most 10.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8ed0c191 2554057f f8e0fa2e.
- 2026-12-18: Doing -> Done. SqlStatementParser parses CREATE TABLE/INDEX, INSERT/REPLACE with upserts and RETURNING, UPDATE, DELETE, DROP and transactions with SQLite 3.50.4's errors; 100% coverage

---
id: BL-447
title: List SqlCatalogue's tables and indexes with their CREATE text and rowids, for sqlite_schema
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Ast/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-21
completed: 2026-12-21
---
# BL-447 — List SqlCatalogue's tables and indexes with their CREATE text and rowids, for sqlite_schema

## Goal

`SqlCatalogue` publicly lists its tables and indexes in creation order, each with its name, table, CREATE text as `sqlite_schema.sql` holds it, and (tables) its rows by rowid, so a database file can be written from a SqlSession; `SELECT ... FROM sqlite_schema` and `sqlite_master` read the same list.

## Context

Found by BL-323. `SqlCatalogue` keeps no CREATE text and its `FindTable`, `RowIds` and indexes are internal, so BL-325 cannot write a file from `Snip.Csvkit.Sqlite`. `schematab.html` says how `sqlite_schema.sql` normalizes the text. `SqlSession.CreateTable` builds its statement from column definitions, with no text, so its text must be written from them. `sqlite_autoindex_*` names are in `fileformat2.html` section 2.6.2. Oracle: the sqlite3 3.50.4 shell; no SQLite source is read.

## Acceptance criteria

- [x] Unit tests pin the listed name, table and CREATE text of tables and indexes made by `Execute` (TEMP, IF NOT EXISTS and AS SELECT included) and by `CreateTable`, as the shell's `sqlite_schema` shows them.
- [x] Unit tests pin the list after DROP and after a ROLLBACK, and a table's rows with their rowids.
- [x] Unit tests pin `SELECT type, name, tbl_name, sql FROM sqlite_schema` and `sqlite_master`.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- Touches gained Execution/README.md (it documents Execution/Statements) and Documentation/Planning/Decisions for ADR-0173; no task in Doing holds them.
- Oracle: the sqlite3 3.50.4 shell from sqlite.org/2025/sqlite-tools-win-x64-3500400.zip; no SQLite source was read.
- Surface for BL-325: `SqlCatalogue.MainObjects` and `TempObjects`, of `SqlSchemaTable` (`Columns`, `RowIdColumn`, `Rows`) and `SqlSchemaIndex` (`Entries` in b-tree order, DESC and partial indexes included). A `sqlite_autoindex_*` has `Sql` null.
- Also changed, as listing the constraints' indexes needs it: constraints on the same columns and collations share one index, with SQLite's `conflicting ON CONFLICT clauses specified`; writing, indexing or dropping a schema table or an automatic index is SQLite's error.
- `rootpage` counts from 2 (ADR-0173).

## Log

- 2026-12-21: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 0d75e7f8 d2378dd3 6ec954f8 f8e0fa2e.
- 2026-12-21: Doing -> Done. SqlCatalogue lists its tables and indexes with their CREATE text, rows by rowid and index entries, and sqlite_schema and sqlite_master read the same list

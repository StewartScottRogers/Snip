# ADR-0172 — Snip.Csvkit.Sql's catalogue lists its objects as sqlite_schema does, with no pages

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-447)

## Context

A database file is written from a `SqlSession` by another project (BL-325), so the catalogue must show its tables and
indexes with their CREATE text, and queries may read `sqlite_schema`. The catalogue kept no text, no index for a
constraint, and has no pages. Behaviour was observed from the sqlite3 3.50.4 shell; no SQLite source is read.

## Decision

- `SqlCatalogue.MainObjects` and `TempObjects` list the tables and indexes in creation order. A table gives its rows by
  rowid. An index gives its entries in b-tree order, as the writer cannot evaluate an indexed expression or a partial
  index's WHERE itself.
- The parser keeps the part of the statement SQLite keeps in `Definition`; nothing rebuilds text from the tree.
- `SqlSession.CreateTable` has no text, so it is composed in the layout SQLite uses for `CREATE TABLE ... AS SELECT`. What
  could only be written with a general expression writer (a DEFAULT that is not a literal) is refused with an error.
- UNIQUE and PRIMARY KEY constraints on the same columns and collations share one `sqlite_autoindex_*`, as in SQLite.
- `rootpage` counts the objects from 2. That is SQLite's value until a table outgrows a page or an object is dropped; NULL
  would never be.

## Consequences

- BL-325 writes the listed text, rows and entries, and numbers the real pages itself.
- csvsql, which needs SQLAlchemy's layout in the file, runs its CREATE TABLE text through `Execute`, not `CreateTable`.

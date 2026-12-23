---
id: BL-458
title: Load a database file's rows into a SqlSession without checking constraints again
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-324]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Snip.Csvkit.Sql.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-458 — Load a database file's rows into a SqlSession without checking constraints again

## Goal

A `SqlSession` loads rows that a database file already holds without checking NOT NULL, CHECK and UNIQUE again, so a file with a row that breaks its own table's constraint reads as SQLite reads it.

## Context

Found by BL-324. SQLite checks constraints only on writing. Observed with the 3.50.4 shell: after `CHECK(a>5)` was added to a table's schema text through `PRAGMA writable_schema`, SELECT still returned its rows; `PRAGMA ignore_check_constraints` stores such rows too. `Reading/SqliteSessionLoader.cs` fills tables through `SqlSession.InsertRows`, which checks every constraint, so such a file is refused with `cannot load table t: CHECK constraint failed: ...`. It also evaluates an untrusted CHECK once per row. ADR-0172.

## Acceptance criteria

- [x] Unit tests read a file whose rows break a CHECK and a NOT NULL constraint and return those rows; a later INSERT that breaks either is still refused.
- [x] A unit test pins what a file with two rows of one UNIQUE key does, with the reason in the project's CLAUDE.md.
- [x] ADR-0172 and `Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md` say what the reader now does.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- `touches` widened: the criteria name ADR-0172 and the CLAUDE.md; the csproj makes `SqlSession.LoadStoredRows` visible to `Snip.Csvkit.Sqlite.UnitLibrary` alone, so that it can stay internal.
- Expected values were compared with the sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, in the scratch folder) on files it wrote and whose schema text was then changed through `PRAGMA writable_schema`: NOT NULL, CHECK (one that fails, one that is slow), UNIQUE as a column constraint, as an index and as an index of an expression, and 44 DEFAULTs of a short record. The PRIMARY KEY file was made by changing bytes of the table and its index.
- Indexes are now made before the tables are filled, because CREATE UNIQUE INDEX refuses rows that repeat a key.
- A table with columns named rowid, oid and _rowid_ is now read: rowids no longer go through a column's name.
- WITHOUT ROWID and generated columns are still refused by name (BL-418).
- Known differences, in ADR-0172: SQLite plans by trusting NOT NULL and unique indexes (`WHERE a=1` finds one of two rows), and its UPDATE checks only what it sets (BL-726). A UNIQUE index's expression is still evaluated for each row (BL-725).

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: af4ad7e8 e1333acf ec0614f9 f8e0fa2e.
- 2026-12-23: Doing -> Done. A database file's rows load without a constraint check, as SQLite reads them; later statements still check every constraint.

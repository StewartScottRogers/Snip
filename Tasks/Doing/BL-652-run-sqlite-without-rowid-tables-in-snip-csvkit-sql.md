---
id: BL-652
title: Run SQLite WITHOUT ROWID tables in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-652 — Run SQLite WITHOUT ROWID tables in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` runs WITHOUT ROWID tables as SQLite 3.50.4 does, and a database file that holds one loads and is written back.

## Context

Part of BL-418, which landed upsert, RETURNING and UPDATE FROM and was split for size. Licence and oracle as BL-418: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements" and "Known differences". Page: sqlite.org `withoutrowid.html`. `SqlCreateTableRun` refuses them with `WITHOUT ROWID tables are not supported yet`. Observed already: `PRIMARY KEY missing on table u`. `SqlTable` keeps rows by rowid and scans in that order; a WITHOUT ROWID table scans in PRIMARY KEY order, its key columns are NOT NULL, it has no rowid name, and INTEGER PRIMARY KEY is an ordinary column. `SqlRowChange`, `SqlUniqueConstraint` and `SqlUpsertTarget` assume a rowid too. In a file the table is an index b-tree whose records begin with the key columns, so `Snip.Csvkit.Sqlite` needs a reader and a writer for it.

## Acceptance criteria

- [ ] Unit tests pin a WITHOUT ROWID table's creation errors, scan order, storage and constraint messages, and its INSERT, UPDATE, DELETE, upsert and RETURNING, observed from the pinned sqlite3 3.50.4 shell.
- [ ] No statement answers `WITHOUT ROWID tables are not supported yet`.
- [ ] A unit test loads a database file with a WITHOUT ROWID table and writes it back; the pinned shell's `PRAGMA integrity_check` on such a file says `ok`, recorded in Notes.
- [ ] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-418.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 9386a794 566d820f 63e525e7 5f9da278.

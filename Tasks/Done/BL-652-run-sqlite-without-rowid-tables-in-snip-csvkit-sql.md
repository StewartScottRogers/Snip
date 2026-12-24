---
id: BL-652
title: Run SQLite WITHOUT ROWID tables in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sql.UnitTests, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-652 — Run SQLite WITHOUT ROWID tables in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` runs WITHOUT ROWID tables as SQLite 3.50.4 does, and a database file that holds one loads and is written back.

## Context

Part of BL-418, which landed upsert, RETURNING and UPDATE FROM and was split for size. Licence and oracle as BL-418: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements" and "Known differences". Page: sqlite.org `withoutrowid.html`. `SqlCreateTableRun` refuses them with `WITHOUT ROWID tables are not supported yet`. Observed already: `PRIMARY KEY missing on table u`. `SqlTable` keeps rows by rowid and scans in that order; a WITHOUT ROWID table scans in PRIMARY KEY order, its key columns are NOT NULL, it has no rowid name, and INTEGER PRIMARY KEY is an ordinary column. `SqlRowChange`, `SqlUniqueConstraint` and `SqlUpsertTarget` assume a rowid too. In a file the table is an index b-tree whose records begin with the key columns, so `Snip.Csvkit.Sqlite` needs a reader and a writer for it.

## Acceptance criteria

- [x] Unit tests pin a WITHOUT ROWID table's creation errors, scan order, storage and constraint messages, and its INSERT, UPDATE, DELETE, upsert and RETURNING, observed from the pinned sqlite3 3.50.4 shell.
- [x] No statement answers `WITHOUT ROWID tables are not supported yet`.
- [x] A unit test loads a database file with a WITHOUT ROWID table and writes it back; the pinned shell's `PRAGMA integrity_check` on such a file says `ok`, recorded in Notes.
- [x] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-418. Decisions: ADR-0364.

Touches widened to the two libraries and the decisions, as no other task in Doing named them: `Session/SqlStoredRowLoad` reads a record in the
key's order, `Storage/SqlValue` and `Connections/SessionContents` share one comparison of stored values, and the decision is ADR-0364.

`PRAGMA integrity_check` of the pinned shell, on files written by `SqliteDatabaseFile.Save`: `ok` for all 5,200. The files were made by the
shell from random schemas (keys of repeated, DESC and COLLATE columns, STRICT, generated and added columns, secondary, partial and expression
indexes, pages of 512 to 4096 bytes, overflow and interior pages, the three text encodings), changed by the same random statements in
the shell and in Snip, and their dumps compared; each was also saved after a change to another table. Of 44,200 statements, 28 answered otherwise,
and one file held other rows. The causes looked into are the order of text in UTF-16 files, which of two unknown names an error gives, and
an UPDATE that the shell runs in another index's order, so that `OR IGNORE` changes another row (the one file; `EXPLAIN QUERY PLAN` shows
it). "Known differences" lists them. 600 of the files were compared with the final code, the others before methods were split.

An UPSERT whose target fits two indexes now means the one checked first, in ordinary tables too (observed). BL-865 is filed for UPDATE with a
correlated subquery over the updated table, an older difference in every table.

Checked beside the affected unit tests: every Csvkit unit test project in a Linux container, BL-651's code included. One test failed there
only because it ran as root, which may write a read-only file (`OpenToReplace_ReadOnlyFile_Fails`), and passed as another user. The 150 Csvkit
integration tests ended Inconclusive, as csvkit has no pinned binary to run.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 9386a794 566d820f 63e525e7 5f9da278.
- 2026-12-24: Doing -> Done. WITHOUT ROWID tables run, load and are written back; quality gates, affected tests and integrity_check pass.

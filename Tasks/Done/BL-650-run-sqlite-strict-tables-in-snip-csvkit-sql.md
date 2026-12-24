---
id: BL-650
title: Run SQLite STRICT tables in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-650 — Run SQLite STRICT tables in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` creates and writes STRICT tables as SQLite 3.50.4 does, and a database file that holds one loads and is written back.

## Context

Part of BL-418, which landed upsert, RETURNING and UPDATE FROM and was split for size. Licence and oracle as BL-418: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements" and "Known differences". Page: sqlite.org `stricttables.html`. `SqlCreateTableRun` refuses them with `STRICT tables are not supported yet`. Observed already: `missing datatype for s2.a`, `cannot store TEXT value in INT column s.a`. An ANY column of a STRICT table converts nothing, unlike one of an ordinary table. `SqlRowWriter` applies affinities and constraints; `SqliteSessionLoaderTests` (Snip.Csvkit.Sqlite) expects a STRICT table to be refused.

## Acceptance criteria

- [x] Unit tests pin a STRICT table's creation errors, stored values and type messages, for INSERT, UPDATE, upsert and each OR conflict, observed from the pinned sqlite3 3.50.4 shell.
- [x] No statement answers `STRICT tables are not supported yet`.
- [x] A unit test loads a database file with a STRICT table and writes it back; the pinned shell's `PRAGMA integrity_check` on such a file says `ok`, recorded in Notes.
- [x] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-418.

Touches widened by `Snip.Csvkit.Sql.UnitLibrary/Session` and its tests: `SqlStoredRowLoad` puts a file's rows in a table. No other task in Doing named them.

Oracle: the sqlite3 3.50.4 shell from sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, fetched again as no copy was left. Its SHA3-256, a17b6e4d58efd95ecda7a77aa2ec0be97022dd91dc8d08a7f827fe3d5993b719, is the one SQLite's download page gave while 3.50.4 was current (web.archive.org copies, August to October 2025); the repository had recorded none. `--version` gives 3.50.4's source ID. No SQLite source was read.

Compared with the shell through `SqlSession`: 494 scripts, 4,075 statements, by rows, message and whether the error is an IntegrityError. What still differs is in `Execution/README.md`, "Known differences", or older than this task (BL-832), or names the other fault of a CREATE TABLE with two (Snip parses the whole statement first).

Files: four databases made by the shell (UTF-8 and UTF-16, pages of 512 and 4,096 bytes; STRICT tables of every type, with indexes, a view, AUTOINCREMENT and columns added by ALTER TABLE) were changed and saved by `snip csv csvsql --db`. The shell's `.dump` was the same but for the change, and `PRAGMA integrity_check` said `ok` each time. Twenty refused statements left the files byte for byte as they were.

A file whose STRICT table holds a value of another type is refused, though SQLite reads it: ADR-0351. WITHOUT ROWID with STRICT keeps its own message (BL-652). Snip has no ALTER TABLE.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d2bdce7e 674a79ac 22bd2b50 5f9da278.
- 2026-12-23: Doing -> Done. STRICT tables are created, written, read from a database file and saved as SQLite 3.50.4 does

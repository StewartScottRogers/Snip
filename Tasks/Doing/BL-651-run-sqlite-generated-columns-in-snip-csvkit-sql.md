---
id: BL-651
title: Run SQLite generated columns in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-651 — Run SQLite generated columns in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` runs tables with VIRTUAL and STORED generated columns as SQLite 3.50.4 does, and a database file that holds one loads and is written back.

## Context

Part of BL-418, which landed upsert, RETURNING and UPDATE FROM and was split for size. Licence and oracle as BL-418: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements" and "Known differences". Page: sqlite.org `gencol.html`. `SqlTableBuilder` and `SqlColumnConstraintText` refuse them with `generated columns are not supported yet`. Observed already: `must have at least one non-generated column`. They touch INSERT's column list and value count, SET, `excluded`, RETURNING, CHECK, indexes and `SELECT *`. In a file a VIRTUAL column is not in the record at all, so `Snip.Csvkit.Sqlite`'s reader and writer must know which columns are stored.

## Acceptance criteria

- [ ] Unit tests pin generated columns, VIRTUAL and STORED: creation errors, values after INSERT, UPDATE and upsert, writes to one refused, and use in CHECK, UNIQUE and an index, observed from the pinned sqlite3 3.50.4 shell.
- [ ] No statement answers `generated columns are not supported yet`.
- [ ] Unit tests load a database file with a VIRTUAL and a STORED column and write it back; the pinned shell's `PRAGMA integrity_check` on such a file says `ok`, recorded in Notes.
- [ ] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-418.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: b7dd77ff 42f65af4 f95f3883 5f9da278.

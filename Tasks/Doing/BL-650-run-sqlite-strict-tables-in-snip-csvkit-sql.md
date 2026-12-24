---
id: BL-650
title: Run SQLite STRICT tables in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-650 — Run SQLite STRICT tables in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` creates and writes STRICT tables as SQLite 3.50.4 does, and a database file that holds one loads and is written back.

## Context

Part of BL-418, which landed upsert, RETURNING and UPDATE FROM and was split for size. Licence and oracle as BL-418: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements" and "Known differences". Page: sqlite.org `stricttables.html`. `SqlCreateTableRun` refuses them with `STRICT tables are not supported yet`. Observed already: `missing datatype for s2.a`, `cannot store TEXT value in INT column s.a`. An ANY column of a STRICT table converts nothing, unlike one of an ordinary table. `SqlRowWriter` applies affinities and constraints; `SqliteSessionLoaderTests` (Snip.Csvkit.Sqlite) expects a STRICT table to be refused.

## Acceptance criteria

- [ ] Unit tests pin a STRICT table's creation errors, stored values and type messages, for INSERT, UPDATE, upsert and each OR conflict, observed from the pinned sqlite3 3.50.4 shell.
- [ ] No statement answers `STRICT tables are not supported yet`.
- [ ] A unit test loads a database file with a STRICT table and writes it back; the pinned shell's `PRAGMA integrity_check` on such a file says `ok`, recorded in Notes.
- [ ] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-418.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d2bdce7e 674a79ac 22bd2b50 5f9da278.

---
id: BL-473
title: Keep a database's triggers and sqlite_stat tables when Snip.Csvkit.Sqlite saves it
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-325, BL-459]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading]
requirement: none
created: 2026-12-21
completed:
---
# BL-473 — Keep a database's triggers and sqlite_stat tables when Snip.Csvkit.Sqlite saves it

## Goal

`SqliteDatabaseFile.Save` keeps the triggers and `sqlite_stat` tables of the file it replaces, where doing so leaves the database right, instead of refusing every file that has one.

## Context

Found by BL-325 (ADR-0174): `Save` refuses a file with anything in `SqliteDatabase.NotLoaded`, so `csvsql --db file.db --insert` fails on a database with a trigger or one ANALYZE has run on. A trigger is its `sqlite_schema` row with root page 0; a `sqlite_stat` table also has rows, which the reader does not read. The session does not fire triggers, so a changed table with a trigger must still be refused. A kept name may clash with an object the session has made since, and dropping a table drops its triggers and statistics. BL-459 did the views (ADR-0182): the session holds them and `Save` writes them back exactly; one it cannot load stays in `NotLoaded` and is refused. Oracle: the sqlite3 3.50.4 shell; no SQLite source is read.

## Acceptance criteria

- [ ] Unit tests save a file with a `sqlite_stat1` table and read back the table's rows.
- [ ] Unit tests pin that a changed table with a trigger is refused with the original file untouched, and what happens to a trigger and statistics on a dropped table.
- [ ] A unit test pins the refusal of a name the session has used since.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BL-459 took the views out of this task's title, goal and first criterion, as it delivered them.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d7755ca1 7570a6e4 ff25a1ab f8e0fa2e.

---
id: BL-473
title: Keep a database's triggers and sqlite_stat tables when Snip.Csvkit.Sqlite saves it
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-325, BL-459]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections/DatabaseConnection.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections/DatabaseConnectionTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Snip.Csvkit.Sqlite.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-473 — Keep a database's triggers and sqlite_stat tables when Snip.Csvkit.Sqlite saves it

## Goal

`SqliteDatabaseFile.Save` keeps the triggers and `sqlite_stat` tables of the file it replaces, where doing so leaves the database right, instead of refusing every file that has one.

## Context

Found by BL-325 (ADR-0174): `Save` refuses a file with anything in `SqliteDatabase.NotLoaded`, so `csvsql --db file.db --insert` fails on a database with a trigger or one ANALYZE has run on. A trigger is its `sqlite_schema` row with root page 0; a `sqlite_stat` table also has rows, which the reader does not read. The session does not fire triggers, so a changed table with a trigger must still be refused. A kept name may clash with an object the session has made since, and dropping a table drops its triggers and statistics. BL-459 did the views (ADR-0182): the session holds them and `Save` writes them back exactly; one it cannot load stays in `NotLoaded` and is refused. Oracle: the sqlite3 3.50.4 shell; no SQLite source is read.

## Acceptance criteria

- [x] Unit tests save a file with a `sqlite_stat1` table and read back the table's rows.
- [x] Unit tests pin that a changed table with a trigger is refused with the original file untouched, and what happens to a trigger and statistics on a dropped table.
- [x] A unit test pins the refusal of a name the session has used since.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BL-459 took the views out of this task's title, goal and first criterion, as it delivered them.

- Decision: ADR-0299. Triggers and statistics are kept beside the session (`SqliteKeptObjects`) and written back.
- `touches` widened: `DatabaseConnection.Close` must save after a table is dropped and made again the same, since the DROP removes
  its trigger; its test pinned the old message; the project file references `Snip.SideEffects`, so that `DiskSqliteFileStore`
  asks the gate; the rest is documents. No other task in Doing named them.
- Observed: a trigger's name clashes with no table, view or index. The clash that can happen is with a view the session could not
  load, and that is what the third criterion's test pins.
- Checked against the sqlite3 3.50.4 shell: 72 runs of `snip csv csvsql --db --query` and the shell on copies of one database (three
  encodings, page sizes 512, 4096 and 65536, eight statements). In the 54 that saved, the schema, `sqlite_stat1`, the rows of table `u` (no other table's) and `integrity_check`
  were the same. 9 broke a UNIQUE constraint in the shell (Snip's own error for them was not checked), and 9 wrote to a table with a trigger and were refused, the file unchanged.
- Filed BL-739: DROP TRIGGER, and refusing at the statement.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d7755ca1 7570a6e4 ff25a1ab f8e0fa2e.
- 2026-12-23: Doing -> Done. Saving a database file keeps its triggers and sqlite_stat tables, and refuses only a written-to table with a trigger or a damaged one.

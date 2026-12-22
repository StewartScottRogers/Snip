---
id: BL-459
title: Run CREATE VIEW and read views in Snip.Csvkit.Sql, and load a database file's views
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-324]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sql.UnitTests, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections/SessionContents.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-459 — Run CREATE VIEW and read views in Snip.Csvkit.Sql, and load a database file's views

## Goal

`Snip.Csvkit.Sql` runs CREATE VIEW and DROP VIEW and reads views in FROM, and `SqliteDatabaseReader` loads a file's views instead of listing them in `NotLoaded`.

## Context

Found by BL-324. `sql2csv --db sqlite:///file.db --query "SELECT * FROM a_view"` works in csvkit; here it is `no such table`, because the Sql library has no views. Page: `lang_createview.html`. Views are `SqliteDatabase.NotLoaded` entries of type `view` (`Reading/SqliteSessionLoader.cs`). Triggers stay there. Oracle: the sqlite3 3.50.4 shell; no SQLite source is read.

## Acceptance criteria

- [x] Unit tests pin CREATE VIEW (column list, TEMP, IF NOT EXISTS), DROP VIEW, a view over a view, a circular view's error and a write to a view's error, observed from the sqlite3 3.50.4 shell.
- [x] Unit tests read a database file with a view and query it.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Views of an untrusted file are SQL text: check it as `SqliteCreateStatement` checks CREATE TABLE before it runs.

- `touches` gained `Writing` and its tests, so that a save writes loaded views back, and the `Connections` tests, whose example of a file that cannot be saved was a view. No task in Doing held them.
- Once BL-332 was done, `touches` also gained the two `CLAUDE.md` files, `SessionContents`' summary and the decisions folder, to correct what they said of views. ADR-0182 is this task's.
- Oracle: the sqlite3 3.50.4 shell from sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, in a scratch folder. No SQLite source was read. Files saved here with views passed its `PRAGMA integrity_check` with the views' text unchanged, in UTF-8 and UTF-16.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 11ae7307 b61ced4e f8e0fa2e.
- 2026-12-22: Doing -> Done. Views run, load from a file and are saved back exactly; full verify and quality gates passed

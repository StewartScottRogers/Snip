---
id: BL-460
title: Refuse a SQLite database file that has a hot rollback journal or a WAL file beside it
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-326]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections]
requirement: none
created: 2026-12-21
completed:
---
# BL-460 — Refuse a SQLite database file that has a hot rollback journal or a WAL file beside it

## Goal

Opening a `sqlite://` database file that has a hot `-journal` file or a `-wal` file beside it is refused with a stated error, since its pages may be from an unfinished transaction.

## Context

Found by BL-324. `fileformat2.html` 1.1: a hot rollback journal must be rolled back before the database is read, and section 4 puts committed pages in the `-wal` file. `SqliteDatabaseReader` is given only the database's stream, so whoever opens the path (BL-326, `Connections/`) must look beside it. Section 3 says when a journal is hot; a zeroed or empty journal is not (`journal_mode=PERSIST` and `TRUNCATE` leave those).

## Acceptance criteria

- [ ] Unit tests, on the injected file seam, pin the refusal for a hot journal and for a `-wal` file that is not empty.
- [ ] Unit tests open a database beside an empty journal and beside one whose header is zeroed.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- BL-325 landed the check: `Writing/SqliteUnfinishedTransaction.RequireNone`, which `SqliteDatabaseFile.Open` and `Save` both call, with unit tests on its file seam (`ISqliteFileStore`). Do not write a second one. What is left is to see that BL-326 opens every file through `SqliteDatabaseFile.Open`, and to pin the refusals there.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 308fdc86 8e01f7fd f8e0fa2e.

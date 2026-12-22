---
id: BL-325
title: Write SQLite database files from a SqlSession
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-324, BL-447]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing]
requirement: none
created: 2026-12-18
completed:
---
# BL-325 — Write SQLite database files from a SqlSession

## Goal

Writing/ saves a SqlSession's catalogue and rows to a SQLite 3 database file that the reader (and the sqlite3 tool) opens.

## Context

csvsql --db sqlite:///file.db --insert creates or appends to a database file. Source: sqlite.org fileformat2. Rows are written to rowid b-trees with page splits and overflow; indexes may be written as empty-compatible b-trees built from the rows. Writing to an existing file reads it with the reader first and rewrites the whole file, atomically through a temporary file and move. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests write then read a database and compare every table, row and schema statement, including a table over several pages and a large text value needing overflow pages.
- [ ] Unit tests check the header fields byte by byte (magic, page size, change counter, schema format 4, text encoding 1).
- [ ] A unit test pins the failed-write path leaving the original file untouched.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- From BL-324: `SqliteDatabaseReader` returns views, triggers and `sqlite_stat` tables in `NotLoaded`. Writing a file that had any must not drop them silently: keep them or refuse the write with a message. See ADR-0172.

BCL survey: System.Text, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. System.IO, System.Buffers.Binary; an injected file seam so tests use memory.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-21: Backlog -> Doing. Criteria at claim: a9eebbdf ed13a344 2bad28d3 f8e0fa2e.

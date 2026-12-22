---
id: BL-326
title: Parse database URLs and connect: sqlite memory and file, other schemes refused
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-325]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections]
requirement: none
created: 2026-12-18
completed:
---
# BL-326 — Parse database URLs and connect: sqlite memory and file, other schemes refused

## Goal

Connections/ parses a SQLAlchemy-style database URL and engine options and opens a SqlSession: `sqlite://` in memory, `sqlite:///relative.db` and `sqlite:////absolute.db` through the reader and writer; any other scheme fails as csvkit's missing driver does.

## Context

Used by csvsql --db/--engine-option and sql2csv --db/--engine-option/--execution-option. Source: SQLAlchemy's `make_url` and the SQLite dialect's URL handling documentation (read only SQLAlchemy documentation until BL-336 records its licence), csvkit 2.2.0 sql2csv.py and csvsql.py for the error texts they add around `create_engine`. Snip never connects to a network (ADR-0153). Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests parse URLs (scheme, user, password, host, port, database, query string) and pin the text of an invalid URL error.
- [ ] Unit tests pin `sqlite://`, `sqlite:///:memory:`, a relative path and an absolute path, on the injected file seam; the session saves back on close for a file database.
- [ ] Unit tests pin a non-sqlite scheme ending in the error text and exit 1 path the task cites from csvkit's source, and each --engine-option key=value form (including a value that is not valid).
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. System.Uri is not a SQLAlchemy URL parser; hand-built.

- From BL-325 (ADR-0174): open and save through `Writing/SqliteDatabaseFile` (`Open`, `Session`, `Save`) with `ISqliteFileStore` as the file seam. `Save` throws while a transaction is open. Save only when something was changed: `Save` refuses a file with a view, a trigger or statistics, so saving after a plain query would make sql2csv fail on such files.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7bdd4999 55cf5a3a eacb0dbf f8e0fa2e.

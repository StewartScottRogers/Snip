---
id: BL-324
title: Create Snip.Csvkit.Sqlite and read SQLite database files into a SqlSession
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests, Snip.slnx, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md, Documentation/Planning/Decisions/README.md]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-324 — Create Snip.Csvkit.Sqlite and read SQLite database files into a SqlSession

## Goal

Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary reads a SQLite 3 database file (header, pages, b-tree tables and indexes, records, overflow pages, sqlite_schema) into a SqlSession's catalogue.

## Context

sql2csv --db sqlite:///file.db reads an existing database; csvsql --db the same. Source: sqlite.org fileformat2 (public domain; no source read). Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). The library references Snip.Csvkit.Sql.UnitLibrary. A database in write-ahead-log mode (header versions 2) or with an unsupported text encoding is refused with SQLite's wording where the documentation gives it, otherwise a stated message in the CLAUDE.md; never half read. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests build database files byte by byte in the test (a fixture builder in the tests) and read back their tables, rows, NULLs, integers of every serial type, reals, text and blobs, citing fileformat2.
- [x] Unit tests pin multi-page tables (interior pages), overflow payloads, and the schema's CREATE TABLE text parsed through the Sql library.
- [x] Unit tests pin a file that is not a database (`file is not a database`), a truncated file, and a WAL file's refusal.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. System.IO (FileStream, BinaryPrimitives for the big-endian fields) is enough; the file seam is an injected Stream.

- `touches` gained ADR-0172 and its index row; no task in Doing touches them.
- Design: `Reading/SqliteDatabaseReader.Read(stream, clock)` returns a new session and the schema objects it has no place for (views, triggers, `sqlite_stat` tables). Index b-trees are not read: the session builds each index from its table's rows. ADR-0172 has the reasons.
- One-off check against the sqlite3 3.50.4 shell: 24 files it wrote (UTF-8, UTF-16le and UTF-16be; page sizes 512, 1024, 4096 and 65536; auto_vacuum none and incremental; 17,143 rows with overflow, added columns, indexes and AUTOINCREMENT) read back with every rowid, type and value the same. Nothing from it is committed.
- Follow-ups: BL-457 (expression depth), BL-458 (constraints on load), BL-459 (views), BL-460 (journals beside the file).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-21: Backlog -> Doing. Criteria at claim: 06479760 43bd1ec0 ac92db1b f8e0fa2e.
- 2026-12-21: Doing -> Done. SqliteDatabaseReader reads a SQLite 3 database file whole into a SqlSession, or refuses it with a message

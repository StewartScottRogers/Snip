---
id: BL-324
title: Create Snip.Csvkit.Sqlite and read SQLite database files into a SqlSession
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests, Snip.slnx]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-324 — Create Snip.Csvkit.Sqlite and read SQLite database files into a SqlSession

## Goal

Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary reads a SQLite 3 database file (header, pages, b-tree tables and indexes, records, overflow pages, sqlite_schema) into a SqlSession's catalogue.

## Context

sql2csv --db sqlite:///file.db reads an existing database; csvsql --db the same. Source: sqlite.org fileformat2 (public domain; no source read). Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). The library references Snip.Csvkit.Sql.UnitLibrary. A database in write-ahead-log mode (header versions 2) or with an unsupported text encoding is refused with SQLite's wording where the documentation gives it, otherwise a stated message in the CLAUDE.md; never half read. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests build database files byte by byte in the test (a fixture builder in the tests) and read back their tables, rows, NULLs, integers of every serial type, reals, text and blobs, citing fileformat2.
- [ ] Unit tests pin multi-page tables (interior pages), overflow payloads, and the schema's CREATE TABLE text parsed through the Sql library.
- [ ] Unit tests pin a file that is not a database (`file is not a database`), a truncated file, and a WAL file's refusal.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. System.IO (FileStream, BinaryPrimitives for the big-endian fields) is enough; the file seam is an injected Stream.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-21: Backlog -> Doing. Criteria at claim: 06479760 43bd1ec0 ac92db1b f8e0fa2e.

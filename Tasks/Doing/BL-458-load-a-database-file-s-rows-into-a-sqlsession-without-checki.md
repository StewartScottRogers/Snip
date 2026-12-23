---
id: BL-458
title: Load a database file's rows into a SqlSession without checking constraints again
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-324]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading]
requirement: none
created: 2026-12-21
completed:
---
# BL-458 — Load a database file's rows into a SqlSession without checking constraints again

## Goal

A `SqlSession` loads rows that a database file already holds without checking NOT NULL, CHECK and UNIQUE again, so a file with a row that breaks its own table's constraint reads as SQLite reads it.

## Context

Found by BL-324. SQLite checks constraints only on writing. Observed with the 3.50.4 shell: after `CHECK(a>5)` was added to a table's schema text through `PRAGMA writable_schema`, SELECT still returned its rows; `PRAGMA ignore_check_constraints` stores such rows too. `Reading/SqliteSessionLoader.cs` fills tables through `SqlSession.InsertRows`, which checks every constraint, so such a file is refused with `cannot load table t: CHECK constraint failed: ...`. It also evaluates an untrusted CHECK once per row. ADR-0172.

## Acceptance criteria

- [ ] Unit tests read a file whose rows break a CHECK and a NOT NULL constraint and return those rows; a later INSERT that breaks either is still refused.
- [ ] A unit test pins what a file with two rows of one UNIQUE key does, with the reason in the project's CLAUDE.md.
- [ ] ADR-0172 and `Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md` say what the reader now does.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

None.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: af4ad7e8 e1333acf ec0614f9 f8e0fa2e.

---
id: BL-460
title: Refuse a SQLite database file that has a hot rollback journal or a WAL file beside it
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-326]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0296-snip-csvkit-sqlite-looks-for-an-unfinished-transaction-beside-both-names-and-again-after-reading.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-460 — Refuse a SQLite database file that has a hot rollback journal or a WAL file beside it

## Goal

Opening a `sqlite://` database file that has a hot `-journal` file or a `-wal` file beside it is refused with a stated error, since its pages may be from an unfinished transaction.

## Context

Found by BL-324. `fileformat2.html` 1.1: a hot rollback journal must be rolled back before the database is read, and section 4 puts committed pages in the `-wal` file. `SqliteDatabaseReader` is given only the database's stream, so whoever opens the path (BL-326, `Connections/`) must look beside it. Section 3 says when a journal is hot; a zeroed or empty journal is not (`journal_mode=PERSIST` and `TRUNCATE` leave those).

## Acceptance criteria

- [x] Unit tests, on the injected file seam, pin the refusal for a hot journal and for a `-wal` file that is not empty.
- [x] Unit tests open a database beside an empty journal and beside one whose header is zeroed.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- BL-325 landed the check: `Writing/SqliteUnfinishedTransaction.RequireNone`, which `SqliteDatabaseFile.Open` and `Save` both call, with unit tests on its file seam (`ISqliteFileStore`). Do not write a second one. What is left is to see that BL-326 opens every file through `SqliteDatabaseFile.Open`, and to pin the refusals there.

- `touches` widened to `Writing/` (no other task in Doing names it): the one check lives there, and it missed a journal beside
  a symbolic link, one that appears while the file is read, and a named pipe, which it opened and so would have waited for (read from the code). ADR-0296 has the decisions.
- BL-326 does open every file through `SqliteDatabaseFile.Open`; `CreateIfMissing` asks the same check before it makes a file.
- What each expectation rests on. Compared by running sqlite3 3.50.4 on Windows with the real journal of a transaction in
  progress: hot journal rolled back; empty, zeroed, wrong magic, cut to 10 and 2,000 bytes, page count zero, a folder: not
  used; beside an empty database: deleted; name in another letter case: used; beside a link: used, beside its target: not;
  no read permission: `unable to open database file`. Logs: with frames, read even by a database in rollback mode; header
  only or empty: nothing read from it. Compared by running libsqlite3 3.46.1 on Linux: beside a link: not used, beside its
  target: used; journal a pipe: waits for ever; a folder: `disk I/O error`; no read permission: `unable to open database file`.
- From documentation only, not compared: a journal naming a super-journal (`atomiccommit.html` 4.2, 5.5; the unit test's
  journal has a name added after its pages and is not a real multi-file journal), and nothing at all was run on macOS.
- What remains possible is listed under Consequences in ADR-0296.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 308fdc86 8e01f7fd f8e0fa2e.
- 2026-12-23: Doing -> Done. Refused beside the link and its target, and again after reading (ADR-0296). Quality gates and affected fast tests pass on Windows; the Unix-only tests have not been run here, CI runs them.

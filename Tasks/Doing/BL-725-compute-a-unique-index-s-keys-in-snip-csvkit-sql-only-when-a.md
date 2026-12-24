---
id: BL-725
title: Compute a UNIQUE index's keys in Snip.Csvkit.Sql only when a statement needs them
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-446, BL-458]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlTable.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlUniqueIndexTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-725 — Compute a UNIQUE index's keys in Snip.Csvkit.Sql only when a statement needs them

## Goal

Reading a database file evaluates no expression of a UNIQUE index, and removing rows that repeat a unique key takes time in proportion to the rows.

## Context

Found by BL-458 (ADR-0172). `SqlTable.Put` asks each `SqlUniqueIndex` for the row's key at once, so loading a file whose index is `CREATE UNIQUE INDEX i ON t(abs(a))` fails with `integer overflow` for one row, and an expression such as `hex(zeroblob(400000000))` is evaluated for every row; SQLite evaluates neither on SELECT. `SqlUniqueIndex.Remove` also searches a list of every rowid whose key has the same hash: with 100,000 rows of one key, `DELETE FROM t WHERE b<100000` took 18 s against 2.6 s for distinct keys (one run each on a loaded PC). BLOB keys of one length share a hash too.

## Acceptance criteria

- [ ] A unit test in `Snip.Csvkit.Sqlite.UnitTests` reads a file whose UNIQUE index expression fails for a stored row and returns the rows; a later INSERT reports the expression's error.
- [ ] Unit tests pin that a later INSERT, UPDATE and DELETE still see every loaded key, a ROLLBACK included.
- [ ] Deleting 100,000 rows of one unique key takes at most twice as long as deleting 100,000 rows of distinct keys, measured and noted here.
- [ ] ADR-0172 and `Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md` no longer say that an index's expression is evaluated on loading.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 02dae0ea 7558fba8 2cd3fb1a 542f3bc3 f8e0fa2e.

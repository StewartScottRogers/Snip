---
id: BL-725
title: Compute a UNIQUE index's keys in Snip.Csvkit.Sql only when a statement needs them
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-446, BL-458]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueKeyComparer.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlTable.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session/SqlStoredRowLoad.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session/SqlSession.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlUniqueIndexTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlUniqueKeyComparerTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session/SqlStoredRowLoadTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing/SqliteDatabaseFileTests.cs, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-725 — Compute a UNIQUE index's keys in Snip.Csvkit.Sql only when a statement needs them

## Goal

Reading a database file evaluates no expression of a UNIQUE index, and removing rows that repeat a unique key takes time in proportion to the rows.

## Context

Found by BL-458 (ADR-0172). `SqlTable.Put` asks each `SqlUniqueIndex` for the row's key at once, so loading a file whose index is `CREATE UNIQUE INDEX i ON t(abs(a))` fails with `integer overflow` for one row, and an expression such as `hex(zeroblob(400000000))` is evaluated for every row; SQLite evaluates neither on SELECT. `SqlUniqueIndex.Remove` also searches a list of every rowid whose key has the same hash: with 100,000 rows of one key, `DELETE FROM t WHERE b<100000` took 18 s against 2.6 s for distinct keys (one run each on a loaded PC). BLOB keys of one length share a hash too.

## Acceptance criteria

- [x] A unit test in `Snip.Csvkit.Sqlite.UnitTests` reads a file whose UNIQUE index expression fails for a stored row and returns the rows; a later INSERT reports the expression's error.
- [x] Unit tests pin that a later INSERT, UPDATE and DELETE still see every loaded key, a ROLLBACK included.
- [x] Deleting 100,000 rows of one unique key takes at most twice as long as deleting 100,000 rows of distinct keys, measured and noted here.
- [x] ADR-0172 and `Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md` no longer say that an index's expression is evaluated on loading.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- 2026-12-24: `touches` widened: the criteria name ADR-0172 and the Sqlite library's `CLAUDE.md`; the key comparison went to its own file; the loader's undo of a row whose key failed had become dead code (`SqlStoredRowLoad`, `SqlSession`, their tests); the save test is in `SqliteDatabaseFileTests`; one line in `KnownDifferences.txt`. No other task in Doing names them.
- Design: each `SqlUniqueIndex` keeps the rows whose keys nobody has needed yet and computes all of them when a key that is not NULL is first compared. When one fails, none is kept and the statement fails, so a duplicate cannot come in. DELETE and undo compute nothing. Rowids are in order under each key, so BL-726 only has to take the last one instead of the first.
- Hashes now cover all of a BLOB, a text after U+0000 and both halves of a number, so a file cannot hold many different keys of one hash that way.
- While one stored row's expression fails, INSERT, OR IGNORE, OR REPLACE, upsert and UPDATE report its error; an INSERT of a NULL key and a DELETE work, and deleting that row ends the error. A save before that fails and leaves the file as it was. SQLite's documentation (`staleexpridx.html`) says a key is stored in the index, which Snip does not read; what SQLite does for a failing expression was not measured. The other results follow `lang_conflict.html`, `lang_upsert.html` and `partialindex.html`, also not measured.
- Timing, 100,000 rows, `DELETE FROM t WHERE b<100000`, 11 rounds alternating the order in one process, Release, processor 100% busy, median (least to most) in seconds. Straight after reading: one key 0.11 (0.07-0.24), distinct 0.13 (0.09-0.34). After an INSERT computed the keys: one key 0.14 (0.09-0.38), distinct 0.21 (0.15-0.28), distinct BLOBs of one length 0.20 (0.12-0.32).

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 02dae0ea 7558fba8 2cd3fb1a 542f3bc3 f8e0fa2e.
- 2026-12-24: Doing -> Done. Reading a database file evaluates no index expression; a UNIQUE index computes its keys when a statement first compares one.

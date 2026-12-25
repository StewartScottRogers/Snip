---
id: BL-951
title: Keep an UPDATE OR REPLACE from giving a NULL it does not set its DEFAULT and deleting another row in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-946]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueConstraint.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlColumnsRead.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlIndexKeys.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlCheckRule.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueIndex.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteWithoutRowIdTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-951 — Keep an UPDATE OR REPLACE from giving a NULL it does not set its DEFAULT and deleting another row in Snip.Csvkit.Sql

## Goal

An UPDATE that does not set a NOT NULL column never puts the column's DEFAULT in place of a NULL the row already has, so it changes no value and deletes no row the statement does not name.

## Context

Found by BL-946 (ADR-0172). Lost data, without a message: a database file with `t(a NOT NULL DEFAULT 1 UNIQUE, b)` holding `(1, 'x')` and `(NULL, 'y')`; `UPDATE OR REPLACE t SET b='q' WHERE rowid=2` makes row 2 `(1, 'q')` and deletes row 1 in Snip (run on 2026-12-24). SQLite 3.53.4, the library Windows ships, leaves row 1 and makes row 2 `(NULL, 'q')`. Only a file whose row already breaks NOT NULL shows it.

`SqlRowWriter.PassesNotNull` checks every column for every UPDATE; `SqlRowChange.ColumnsSet` has the columns set. That an UPDATE is refused because of a NOT NULL or CHECK it does not set is a line in `KnownDifferences.txt`, not lost data: it may go with this if the same change ends it. `SqlUniqueConstraint.Holds` counts a column whose value changed though it is not set as set, for this DEFAULT and for a STORED value the file has wrong. What SQLite does with such a STORED value was not measured.

## Acceptance criteria

- [x] A unit test on such a file pins that UPDATE OR REPLACE, and UPDATE under a column's own NOT NULL ON CONFLICT REPLACE, of another column leave the NULL and every other row as they were.
- [x] A unit test pins that an UPDATE that sets the column to NULL still gets the DEFAULT under REPLACE and still fails without it.
- [x] ADR-0172 and `KnownDifferences.txt` say what still differs.
- [x] `Snip.Csvkit.Sql.UnitLibrary` meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

- `touches` changed: what an expression depends on moved from `SqlIndexKeys` to `SqlColumnsRead`, as a CHECK (`SqlCheckRule`) needs it too; `SqlUniqueIndex` and the WITHOUT ROWID tests only lose a wrong statement about SQLite. The tests need a file that breaks its constraints, so none is in `SqlRowWriterTests`. The README of `Execution` had no word on which constraints an UPDATE is held to. No other task in Doing names these files.
- Observed on 2026-12-24 with SQLite 3.53.4 (the library Windows ships) and 3.49.1 (the one of a Python already here), called from a C# probe on files changed through `PRAGMA writable_schema`; both gave the same answers for every case, and the pinned 3.50.4, which lies between them, was not run. No SQLite source was read.
- The same change ends the refusal of an UPDATE for a NOT NULL or CHECK it does not set, so that line of `KnownDifferences.txt` is gone. NOT NULL of a generated column is checked whatever is set, in SQLite too.
- BL-946 counted a STORED key that writing the row corrects as set. SQLite keeps both rows, so that is gone: under OR REPLACE it deleted one.
- Which of several rows of one key is taken: a binary search from the middle predicts SQLite for all 180 layouts of an index of one page tried (0 to 5 smaller keys, 2 to 6 equal, 0 to 5 larger), and not over several pages. It explains BL-726: two equal rows and one larger key give the larger rowid. Snip keeps the largest rowid; ADR-0172 says why.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 4b14ec7f 16754be8 dd05ce24 01c39457.
- 2026-12-24: Doing -> Done. An UPDATE is held only to the NOT NULL, CHECK and UNIQUE constraints of what it sets, so a NULL it does not set stays and no other row is deleted, also in the saved file. Quality gates pass; all 11 affected test projects pass.

---
id: BL-951
title: Keep an UPDATE OR REPLACE from giving a NULL it does not set its DEFAULT and deleting another row in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-946]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlRowWriter.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlUniqueConstraint.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlRowWriterTests.cs, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading/SqliteSessionLoaderTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md]
requirement: none
created: 2026-12-24
completed:
---
# BL-951 — Keep an UPDATE OR REPLACE from giving a NULL it does not set its DEFAULT and deleting another row in Snip.Csvkit.Sql

## Goal

An UPDATE that does not set a NOT NULL column never puts the column's DEFAULT in place of a NULL the row already has, so it changes no value and deletes no row the statement does not name.

## Context

Found by BL-946 (ADR-0172). Lost data, without a message: a database file with `t(a NOT NULL DEFAULT 1 UNIQUE, b)` holding `(1, 'x')` and `(NULL, 'y')`; `UPDATE OR REPLACE t SET b='q' WHERE rowid=2` makes row 2 `(1, 'q')` and deletes row 1 in Snip (run on 2026-12-24). SQLite 3.53.4, the library Windows ships, leaves row 1 and makes row 2 `(NULL, 'q')`. Only a file whose row already breaks NOT NULL shows it.

`SqlRowWriter.PassesNotNull` checks every column for every UPDATE; `SqlRowChange.ColumnsSet` has the columns set. That an UPDATE is refused because of a NOT NULL or CHECK it does not set is a line in `KnownDifferences.txt`, not lost data: it may go with this if the same change ends it. `SqlUniqueConstraint.Holds` counts a column whose value changed though it is not set as set, for this DEFAULT and for a STORED value the file has wrong. What SQLite does with such a STORED value was not measured.

## Acceptance criteria

- [ ] A unit test on such a file pins that UPDATE OR REPLACE, and UPDATE under a column's own NOT NULL ON CONFLICT REPLACE, of another column leave the NULL and every other row as they were.
- [ ] A unit test pins that an UPDATE that sets the column to NULL still gets the DEFAULT under REPLACE and still fails without it.
- [ ] ADR-0172 and `KnownDifferences.txt` say what still differs.
- [ ] `Snip.Csvkit.Sql.UnitLibrary` meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.
## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 4b14ec7f 16754be8 dd05ce24 01c39457.

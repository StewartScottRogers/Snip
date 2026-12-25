---
id: BL-866
title: Let an UPDATE's subqueries see the rows changed before in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/SqlColumnBinding.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-866 — Let an UPDATE's subqueries see the rows changed before in Snip.Csvkit.Sql

## Goal

An UPDATE whose SET has a subquery that reads the updated table gives each row what SQLite 3.50.4 gives it.

## Context

Found by BL-652; no SQLite source is read. `SqlUpdateRun` computes every row's new values before it writes the first. Observed from the pinned sqlite3 3.50.4 shell, in ordinary and WITHOUT ROWID tables alike: SQLite first decides which rows WHERE is true for, then goes through them, and computes each one's SET when it comes to it. So a subquery that names the row (a correlated one) sees the rows changed before it, while one that does not is computed once, for the first row, and kept. After `CREATE TABLE q(a, b)` with rows (1,4), (2,4), (3,4):

- `UPDATE q SET b = (SELECT sum(x.b) FROM q AS x WHERE x.a <= q.a)` gives 4, 8, 16. Snip gives 4, 8, 12.
- `UPDATE q SET b = (SELECT max(b) FROM q) + 1` gives 5, 5, 5 in both, and must go on doing so: computing at each row's turn without keeping the uncorrelated subquery's value gives 5, 6, 7.

UPDATE FROM computes its values before the first write in SQLite too (observed), and stays as it is. When a REPLACE moves another row to a later one's key, `SqlFoundRow.ChangeOf` computes that row's SET at its turn already (ADR-0364).

## Acceptance criteria

- [x] Unit tests pin an UPDATE with a correlated subquery, an uncorrelated one, one inside CASE, `IN` and `EXISTS`, and one in WHERE, each over the updated table, as observed from the pinned sqlite3 3.50.4 shell.
- [x] "Known differences" in `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md` no longer lists it.
- [x] `Snip.Csvkit.Sql.UnitLibrary` meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

Filed by BL-652.

- 2026-12-24: `touches` widened by `SqlColumnBinding.cs`, which says whether a column is a trigger's OLD or NEW. No other task in Doing names it.
- Decision: ADR-0436. A subquery that names nothing outside itself runs once, wherever it stands; that is found by planning it, not from its first run.
- The same rule holds for DO UPDATE's subqueries (observed), which ran for every row; fixed here as it is the same code.
- Left different, in `Execution/README.md`: where SQLite's planner copies rows once (automatic index, grouped subquery in a join).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 44448ec9 8dfdd70d 01c39457.
- 2026-12-24: Measured: Snip.Csvkit.Sql 100% line and branch, complexity and CRAP at most 10; 5,669 unit tests pass. Correlated subqueries over 1,000 rows take as long
  as before; one that names nothing outside itself went from 1.7 to 0.5 seconds.
- 2026-12-24: Doing -> Done. UPDATE and DO UPDATE subqueries behave as the pinned shell's; ADR-0436

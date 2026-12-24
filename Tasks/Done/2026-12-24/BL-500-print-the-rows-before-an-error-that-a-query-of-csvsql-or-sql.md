---
id: BL-500
title: Print the rows before an error that a query of csvsql or sql2csv meets part-way
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-333, BL-459]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-500 — Print the rows before an error that a query of csvsql or sql2csv meets part-way

## Goal

When a query fails part-way through its rows, csvsql and sql2csv have printed the header and the rows csvkit prints first: every row before the failing one except the last.

## Context

Found by BL-333 (ADR-0181). csvkit iterates SQLAlchemy's result (`sql2csv.py` lines 86-91, `csvsql.py` lines 261-265), which steps SQLite one row at a time (SQLAlchemy 2.1.10 `engine/cursor.py`), so `select abs(x) from t`, with the smallest integer in row 3, prints one row and then fails (Python's cursor drops the row it holds when the next step fails). The first row is stepped by `exec_driver_sql` itself, so a failure there prints nothing. The error a fetch raises names no statement: `_handle_dbapi_exception` is given None, so there is no `[SQL: ...]` line. `SqlSession.Execute` returns every row at once, so Snip prints none and shows the statement. Of several `--query` values only the last is printed, and csvkit steps the earlier ones to their first row only, so an error in a later row of one of those never shows; Snip reports it. Confirm which plans SQLite steps lazily (ORDER BY and GROUP BY read everything first) with the sqlite3 3.50.4 shell.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- Corrected on 2026-12-22, in Backlog, by the coordinating session under Stewart's delegation of behaviour decisions: the Goal, Context and first criterion said two rows. The evidence: CPython v3.14.0 `Modules/_sqlite/cursor.c` `pysqlite_cursor_iternext` takes the current row, steps to the next, and when that step fails drops the row it took. SQLAlchemy 2.1.10's `_fetchiter_impl` calls `fetchone` row by row. So a query that fails in its third row prints the header and **one** row, not two; one that fails in its second prints the header only; one that fails in its first prints nothing and shows the statement.
- Measured with the sqlite3 3.50.4 shell, which prints each row as it is stepped: lazy are a plain SELECT, WHERE, joins, DISTINCT, UNION ALL, several VALUES, a LIMIT (which stops before a later bad row: Snip fails there today), ORDER BY the rowid, a subquery in FROM, a view and a recursive CTE. Nothing comes before the error with GROUP BY, an aggregate, UNION, ORDER BY another column, or a MATERIALIZED CTE.
- The work is in `Snip.Csvkit.Sql`'s `Execution/Select` (`SqlCoreRun` builds every row before it returns) and `Execution/Compound`, not only in `Session`: widen `touches`. A stream of rows that `Execute` reads whole for every subquery, and `SqlSession` reads row by row, keeps subqueries as they are.

Closed by BL-928 without building it, by the rule of ADR-0395: only a query that fails part-way shows it, and both report the error with exit 1. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin that a query failing in its third row prints the header and one row, one failing in its second row the header only, each then the error with no `[SQL: ...]` line, exit 1, and that one failing in its first row prints nothing and shows the statement.
- A unit test pins that a query with ORDER BY that fails in any row prints nothing.
- Each library changed and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a query that fails part-way shows it, and both report the error with exit 1.

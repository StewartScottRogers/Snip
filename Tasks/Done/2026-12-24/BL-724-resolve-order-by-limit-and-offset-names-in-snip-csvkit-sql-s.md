---
id: BL-724
title: Resolve ORDER BY, LIMIT and OFFSET names in Snip.Csvkit.Sql's subqueries and compounds as SQLite does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Compound, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Compound]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-724 — Resolve ORDER BY, LIMIT and OFFSET names in Snip.Csvkit.Sql's subqueries and compounds as SQLite does

## Goal

A name in the ORDER BY, LIMIT or OFFSET of a correlated subquery or a compound SELECT resolves, or fails, as in SQLite 3.50.4.

## Context

Found by BL-446; each line was observed from the pinned sqlite3 3.50.4 shell (Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md; no SQLite source is read) over `t(a, b)`, `u(c, d)` and `k(Id INTEGER PRIMARY KEY, v)`:

- A subquery's ORDER BY, LIMIT and OFFSET do not see the outer row: `SELECT (SELECT c FROM u ORDER BY t.a LIMIT 1) FROM t` and `SELECT (SELECT c FROM u LIMIT 1 OFFSET t.rowid = 3) FROM t` are `no such column`. Here they run (`Execution/Select/SqlCorePlan.cs`: `Filters` and `NoSources` keep `Outer`).
- A compound's ORDER BY term matches a result column by what both names reach, not by the name: `SELECT t.a FROM t, t t2 UNION SELECT 1 ORDER BY a`, `SELECT k2.id FROM k JOIN k k2 USING(id) UNION SELECT 1 ORDER BY id` and `SELECT (SELECT a UNION SELECT 0 ORDER BY a) FROM t` are `1st ORDER BY term does not match any column in the result set`. Here they sort. A `*` column does match by name alone. `Execution/Compound/SqlCompoundOrdering.cs` resolves only where a rowid's name is written (`SqlRelation.AreSameColumn`).
- That holds inside an expression too: `SELECT rowid+1 FROM t UNION SELECT 1 ORDER BY oid+1` sorts in SQLite and is `1st ORDER BY term does not match ...` here.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Filed by BL-446.

Closed by BL-928 without building it, by the rule of ADR-0395: only names that SQLite refuses or matches by a finer rule show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests, observed from the pinned shell, pin every query above and a subquery's ORDER BY and LIMIT that name only its own columns.
- The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only names that SQLite refuses or matches by a finer rule show it.

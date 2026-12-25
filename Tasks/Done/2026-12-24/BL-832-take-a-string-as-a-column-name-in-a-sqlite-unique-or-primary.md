---
id: BL-832
title: Match SQLite on a string as a constraint column, quote() of a REAL of 2^63 and the affinity of excluded
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Scalar, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Scalar]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-832 — Match SQLite on a string as a constraint column, quote() of a REAL of 2^63 and the affinity of excluded

## Goal

`snip csv csvsql --query` answers these three cases as SQLite 3.50.4 does; today each differs, in ordinary and STRICT tables alike.

## Context

Found by BL-650 while comparing scripts with the sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, SHA3-256 a17b6e4d58efd95ecda7a77aa2ec0be97022dd91dc8d08a7f827fe3d5993b719). No SQLite source is read. Observed:

- `CREATE TABLE u(a INT, PRIMARY KEY('a'))`, and `UNIQUE('a')`, name the column a. Snip: `expressions prohibited in PRIMARY KEY and UNIQUE constraints`. Start at `SqlIndexParts.ConstraintPart` and `SqlTableBuilder.AliasCandidate`.
- `quote(9223372036854775808.0)` is `9.22337203685477581e+18`. Snip: `9.2233720368547758e+18` (ADR-0167).
- `INSERT INTO o VALUES(1,'5') ON CONFLICT(id) DO UPDATE SET f = typeof(excluded.v)`, with `id INTEGER PRIMARY KEY, v INT` and no CHECK, gives `text`; Snip gives `integer`. With a CHECK, or for a conflict in a UNIQUE index, both give `integer`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only odd SQL shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins each of the three cases, observed from the pinned sqlite3 3.50.4 shell.
- "Known differences" in `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md` no longer lists them.
- `Snip.Csvkit.Sql.UnitLibrary` meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only odd SQL shows it.

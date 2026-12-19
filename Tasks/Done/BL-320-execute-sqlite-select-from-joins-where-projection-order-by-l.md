---
id: BL-320
title: Execute SQLite SELECT: FROM, joins, WHERE, projection, ORDER BY, LIMIT
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-340, BL-342, BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-320 — Execute SQLite SELECT: FROM, joins, WHERE, projection, ORDER BY, LIMIT

## Goal

Execution/Select runs a parsed SELECT without grouping or compound operators over in-memory tables: FROM (tables, aliases, subqueries), inner/left/cross/natural joins and USING, WHERE, result columns (`*`, `t.*`, expressions, aliases and SQLite's column naming), DISTINCT, ORDER BY (ordinals, aliases, collations, NULLS ordering), LIMIT/OFFSET.

## Context

Source: sqlite.org lang_select (column naming under 'The result set column names', join semantics, ORDER BY rules). Tables come through an ITableSource interface declared here, which the Session task (BL-323) implements, so this task depends on no storage engine. Compose GROUP BY and compound operators in BL-321 without editing these files. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin each clause above on small in-memory tables, citing lang_select.
- [x] Unit tests pin result column names for `a`, `t.a`, `a AS x`, `1+1`, `*`, and duplicate names.
- [x] Unit tests pin `no such table: t`, `no such column: c` and `ambiguous column name: c` text.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- 2026-12-18 (coordinator): BL-340 parses a NATURAL join that also has ON or USING; SQLite rejects it after parsing, so this executor must raise SQLite's error for it (measure the text on the pinned 3.50.4 shell). Implement `ISqlEvaluationScope` from BL-342 (`Evaluation/README.md`). BL-340 also stores `(t JOIN u) AS x` as `(SELECT * FROM join) AS x`; SQLite resolves `x.b` and `t.b` but not `x.*` — decide and measure.

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. LINQ over lists is fine for scans; no index structures are needed, tables are small.

- 2026-12-18 (BL-320 run): Execution/Select holds `SqlSelectExecutor` over `SqlSelectEnvironment` (tables via `ITableSource`, functions, statement time, parameters) and `SqlSelectFrame`, the `ISqlEvaluationScope`. It runs FROM (tables, aliases, subqueries, VALUES; inner/comma/CROSS/LEFT/RIGHT/FULL/NATURAL joins, ON, USING), WHERE, result columns and SQLite's naming (subquery names made unique, `b:1`), DISTINCT, ORDER BY (ordinals, aliases, collations, NULLS), LIMIT/OFFSET, and scalar/EXISTS/IN subqueries, correlated or not. Design notes, seams and known differences are in `Execution/README.md`, linked from the library CLAUDE.md's Execution row (one row edited, outside touches; no Doing task touches it).
- Every gap in lang_select was measured on the pinned 3.50.4 shell: `a NATURAL join may not have an ON or USING clause` (raised after the right side is found), `cannot join using column c - column not present in both tables`, name-check order (FROM, LIMIT, OFFSET, result columns, WHERE, ON, ORDER BY), `misuse of aggregate function name()`, `datatype mismatch` for LIMIT, ordinal rules (integer literal up to 2^31-1 with unary +/-; `Nth ORDER BY term out of range - should be between 1 and N`), `*` ambiguity (`main.x.b`, `*.x.a`), `no tables specified`, collation of subquery columns.
- Decided (coordinator's question): `(t JOIN u) AS x`, which the parser stores as `(SELECT * FROM join) AS x`, runs as that subquery: `x.b` resolves as in SQLite; `t.b` does not and `x.*` does (both differ from SQLite). The tree cannot tell it from a written subquery; recorded in Execution/README.md with the other known differences.
- Row order: SQLite promises none without ORDER BY; tests pin the shell's order (scan order, left table outermost, RIGHT/FULL unmatched right rows last), which csvsql prints, marked observed.
- For BL-321: plug in `ISqlGroupingStage` (frames via `SqlSelectFrame.WithAggregates`), `ISqlCompoundRunner` (`ExecuteBody` runs a part) and `ISqlCommonTableBinder` through `SqlSelectEnvironment`; without them the executor refuses with a `... not supported yet` SqlException. Subqueries in expressions, correlated ones included, already run here. `VALUES (count(*))` (SQLite: 1) and `HAVING clause on a non-aggregate query` are the grouping stage's. Table-valued functions (json_each, ...) are `no such table: name`; none is built in.
- 299 new test rows (2467 in the project, all green); Snip.Csvkit.Sql.UnitLibrary at 100% line and 100% branch, worst CRAP 10, complexity at most 10; build -warnaserror and dotnet format clean.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 7409b587 3a9ae3d0 c2b976e7 f8e0fa2e.
- 2026-12-18: Doing -> Done. SELECT executor runs joins, WHERE, projection naming, DISTINCT, ORDER BY and LIMIT as SQLite 3.50.4; library at 100% line and branch

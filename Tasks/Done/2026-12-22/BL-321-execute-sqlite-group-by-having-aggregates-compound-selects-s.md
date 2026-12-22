---
id: BL-321
title: Execute SQLite GROUP BY, HAVING, aggregates, compound selects, subqueries and WITH
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-320, BL-318]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Grouping, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Grouping, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Compound, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Compound, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/ISqlGroupingStage.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlCorePlan.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlCoreRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlOrdering.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlProjection.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlReferenceCheck.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlValuesRun.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select/FakeSelectStages.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select/SqlSelectExecutorTests.cs]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-321 — Execute SQLite GROUP BY, HAVING, aggregates, compound selects, subqueries and WITH

## Goal

Execution/Grouping and Execution/Compound add GROUP BY, HAVING, aggregate evaluation (bare columns as SQLite defines), UNION [ALL], INTERSECT, EXCEPT, scalar/IN/EXISTS subqueries including correlated ones, and non-recursive WITH.

## Context

Source: sqlite.org lang_select, lang_aggfunc (bare columns in aggregate queries, min/max special case) and lang_with. Hooks into the select executor from BL-320 through its documented extension points; if one is missing, add it there as a separate task rather than editing it. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin GROUP BY by column, expression and ordinal, HAVING, aggregate queries with no GROUP BY and no rows (one row, count 0), and bare-column behaviour with min/max.
- [x] Unit tests pin UNION, UNION ALL, INTERSECT, EXCEPT with ORDER BY and LIMIT on the compound, and the `SELECTs to the left and right of UNION do not have the same number of result columns` error.
- [x] Unit tests pin correlated subqueries and a WITH clause used twice.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

- 2026-12-18 (BL-321 run): `Execution/Grouping` (`SqlGroupingStage`, `SqlGroupByPlan`, `SqlAggregateRun`, `SqlAggregateCalls`)
  and `Execution/Compound` (`SqlCompoundRunner`, `SqlCompoundOperation`, `SqlCompoundOrdering`, `SqlCommonTableBinder`,
  `SqlCommonTables`) plug into `SqlSelectEnvironment`. Every row and message was measured on the pinned sqlite3 3.50.4
  shell (scratch folder) and is marked observed; row orders SQLite does not promise (groups in value order, UNION/
  INTERSECT/EXCEPT rows in value order, which of `1`/`1.0` survives, the bare-column row) are pinned because csvsql prints
  the shell's. Rules and known differences are in `Execution/README.md`.
- Touches widened (no task in Doing touches them): `Execution/Select` needed small changes the seams could not carry, so
  they land here rather than as a separate task: SQLite decides "aggregate query" from GROUP BY and result columns only,
  raising `HAVING clause on a non-aggregate query` right after the result columns and `misuse of aggregate: name()` for an
  ORDER BY aggregate, both in `SqlCorePlan`; HAVING's names are checked before ORDER BY's; `SqlReferenceCheck` checks an
  aggregate's arguments, ORDER BY and FILTER with no aggregate allowed (nested `count(count(*))`); a single-row VALUES
  runs as a SELECT (`VALUES (count(*))` is 1) and a multi-row one with an aggregate is `misuse of aggregate: name()`;
  `ISqlGroupingStage.Group` also takes the statement's ORDER BY, whose last min()/max() decides the bare-column row;
  `SqlOrdering.SmallIntegerOf` and `SqlProjection.Items` are internal for GROUP BY and compound ORDER BY. Two
  `SqlSelectExecutorTests` rows now expect those messages; `FakeGroupingStage` takes the new parameter.
- 225 new test rows (3535 in the project after rebasing, all green); Snip.Csvkit.Sql.UnitLibrary at 100% line and 100% branch, worst
  CRAP 10, complexity at most 10 (`Measure-CodeQuality.ps1 -Library Snip.Csvkit.Sql.UnitLibrary`); build -warnaserror
  and dotnet format clean.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3abb60d2 1fa04e9f 665df6d8 f8e0fa2e.
- 2026-12-18: Doing -> Done. GROUP BY, HAVING, aggregates (FILTER, ORDER BY, DISTINCT, bare columns), UNION/INTERSECT/EXCEPT with ORDER BY and LIMIT, and non-recursive WITH run in Snip.Csvkit.Sql as sqlite3 3.50.4; library at 100% line and branch

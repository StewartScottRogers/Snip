---
id: BL-321
title: Execute SQLite GROUP BY, HAVING, aggregates, compound selects, subqueries and WITH
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-320, BL-318]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Grouping, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Grouping, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Compound, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Compound]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-321 — Execute SQLite GROUP BY, HAVING, aggregates, compound selects, subqueries and WITH

## Goal

Execution/Grouping and Execution/Compound add GROUP BY, HAVING, aggregate evaluation (bare columns as SQLite defines), UNION [ALL], INTERSECT, EXCEPT, scalar/IN/EXISTS subqueries including correlated ones, and non-recursive WITH.

## Context

Source: sqlite.org lang_select, lang_aggfunc (bare columns in aggregate queries, min/max special case) and lang_with. Hooks into the select executor from BL-320 through its documented extension points; if one is missing, add it there as a separate task rather than editing it. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin GROUP BY by column, expression and ordinal, HAVING, aggregate queries with no GROUP BY and no rows (one row, count 0), and bare-column behaviour with min/max.
- [ ] Unit tests pin UNION, UNION ALL, INTERSECT, EXCEPT with ORDER BY and LIMIT on the compound, and the `SELECTs to the left and right of UNION do not have the same number of result columns` error.
- [ ] Unit tests pin correlated subqueries and a WITH clause used twice.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3abb60d2 1fa04e9f 665df6d8 f8e0fa2e.

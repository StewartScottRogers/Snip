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
completed:
---
# BL-320 — Execute SQLite SELECT: FROM, joins, WHERE, projection, ORDER BY, LIMIT

## Goal

Execution/Select runs a parsed SELECT without grouping or compound operators over in-memory tables: FROM (tables, aliases, subqueries), inner/left/cross/natural joins and USING, WHERE, result columns (`*`, `t.*`, expressions, aliases and SQLite's column naming), DISTINCT, ORDER BY (ordinals, aliases, collations, NULLS ordering), LIMIT/OFFSET.

## Context

Source: sqlite.org lang_select (column naming under 'The result set column names', join semantics, ORDER BY rules). Tables come through an ITableSource interface declared here, which the Session task (BL-323) implements, so this task depends on no storage engine. Compose GROUP BY and compound operators in BL-321 without editing these files. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin each clause above on small in-memory tables, citing lang_select.
- [ ] Unit tests pin result column names for `a`, `t.a`, `a AS x`, `1+1`, `*`, and duplicate names.
- [ ] Unit tests pin `no such table: t`, `no such column: c` and `ambiguous column name: c` text.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- 2026-12-18 (coordinator): BL-340 parses a NATURAL join that also has ON or USING; SQLite rejects it after parsing, so this executor must raise SQLite's error for it (measure the text on the pinned 3.50.4 shell). Implement `ISqlEvaluationScope` from BL-342 (`Evaluation/README.md`). BL-340 also stores `(t JOIN u) AS x` as `(SELECT * FROM join) AS x`; SQLite resolves `x.b` and `t.b` but not `x.*` — decide and measure.

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. LINQ over lists is fine for scans; no index structures are needed, tables are small.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 7409b587 3a9ae3d0 c2b976e7 f8e0fa2e.

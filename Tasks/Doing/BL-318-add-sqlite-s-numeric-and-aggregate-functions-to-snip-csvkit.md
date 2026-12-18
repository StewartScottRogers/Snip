---
id: BL-318
title: Add SQLite's numeric and aggregate functions to Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Numeric, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Numeric, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Aggregates, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Aggregates]
model: sonnet
requirement: none
created: 2026-12-18
completed:
---
# BL-318 — Add SQLite's numeric and aggregate functions to Snip.Csvkit.Sql

## Goal

One file per function: abs, round, ceil/floor/trunc, the math functions (sqrt, pow, ln, log, exp, sin..., pi, mod, sign), and the aggregates count, sum, total, avg, min, max, group_concat/string_agg, with DISTINCT.

## Context

Source: sqlite.org lang_corefunc, lang_aggfunc and lang_mathfunc. Aggregates implement IAggregateFunction from BL-338; the grouping executor (BL-321) drives them. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] A unit test per function pins its documented examples, NULL handling and integer-versus-real results, citing the page.
- [ ] Unit tests pin sum overflow (`integer overflow` error), total returning real, avg of no rows NULL, count(*) versus count(x), group_concat's default separator and ordering of input.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text, System.Globalization, System.Collections.Generic cover it; no SQL package exists or may be added, so behaviour is hand-built from sqlite.org's documentation. Math.Round with MidpointRounding.AwayFromZero is SQLite's round; Math.* for the rest.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 93c77c1a 548294fc f8e0fa2e.

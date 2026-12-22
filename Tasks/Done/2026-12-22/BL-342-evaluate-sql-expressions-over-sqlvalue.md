---
id: BL-342
title: Evaluate SQL expressions over SqlValue
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-339, BL-338]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Evaluation]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-342 — Evaluate SQL expressions over SqlValue

## Goal

Evaluation/ evaluates every expression node: arithmetic, comparison with affinity and collation, three-valued logic, CASE, CAST, BETWEEN, IN, LIKE, GLOB, IS, concatenation and function dispatch through the registry.

## Context

Source: sqlite.org lang_expr, datatype3 and lang_corefunc (LIKE/GLOB). Subquery nodes call an evaluator callback supplied by the executor, so this task has no dependency on execution. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin integer overflow to real, integer division and `%` by zero giving NULL, `||`, bitwise operators and unary operators, each citing the lang_expr section.
- [x] Unit tests pin NULL propagation and three-valued AND, OR, NOT, IN and BETWEEN.
- [x] Unit tests pin CAST to every affinity and LIKE (case-insensitive ASCII, ESCAPE) and GLOB.
- [x] A call to an unregistered function raises SqlException `no such function: name`.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. System.Numerics for checked 64-bit overflow (Math.BigMul / checked arithmetic); System.Globalization.CultureInfo.InvariantCulture for number text.

Delivered: Evaluation/ holds SqlExpressionEvaluator (Evaluate, IsTrue) over the seam ISqlEvaluationScope (columns with affinity and collation, parameters, subqueries, IN-table rows, aggregate values, statement time), which BL-320's executor implements; tests fake it. Design and observed rules are in Evaluation/README.md, linked from the library's CLAUDE.md table (one row edited, outside touches, as the coordinator asked). Every behaviour the pages leave open was measured on the pinned sqlite3 3.50.4 shell (single-value IN collation, -2^63 literal, hex-minimum negation error, CAST(x AS) as NUMERIC, the [-2^51, 2^51) NUMERIC narrowing, LIKE escape rules, GLOB sets, row-value and IN(...) term errors, FILTER/ORDER BY on scalar calls). Not observable: REGEXP with no function (the shell builds one in), so `no such function: REGEXP` is inferred from the shell naming operator functions as written. The tree keeps no operator spelling, so GLOB()/REGEXP() messages are upper case where SQLite echoes the spelling. A NATURAL join with ON/USING (BL-340) is execution's error, not evaluation's. Functions/Numeric (BL-318) has its own internal SqlNumericPrefix; the two could be merged later.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 6b1c15c2 db6d72e9 42c68a88 07224f7e f8e0fa2e.
- 2026-12-18: Delivered by sub-agent: 30 production files, 23 test files (about 560 evaluation test rows); library 100% line and branch, worst CRAP 10; build -warnaserror clean.
- 2026-12-18: Doing -> Done. SqlExpressionEvaluator evaluates every expression node as SQLite 3.50.4 does, over ISqlEvaluationScope

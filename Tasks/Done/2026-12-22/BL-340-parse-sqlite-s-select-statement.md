---
id: BL-340
title: Parse SQLite's SELECT statement
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-339]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Select]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-340 — Parse SQLite's SELECT statement

## Goal

Parsing/Select parses a full SELECT into the tree: columns and aliases, FROM with joins and subqueries, WHERE, GROUP BY, HAVING, compound operators, ORDER BY, LIMIT/OFFSET, DISTINCT, WITH common table expressions.

## Context

Source: sqlite.org lang_select and lang_with syntax diagrams. Window functions and RECURSIVE ctes are outside the subset (ADR-0153) and raise SQLite's syntax error text rather than parse. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests parse every clause above and compare the tree, including `JOIN ... ON/USING`, `NATURAL`, `LEFT [OUTER]`, `CROSS`, comma joins, `UNION [ALL]`/`INTERSECT`/`EXCEPT`, `LIMIT a, b` and `LIMIT a OFFSET b`.
- [x] Malformed SELECTs raise SqlException with SQLite's text, pinned by tests.
- [x] OVER (window) and WITH RECURSIVE are refused with the text the task records in the project CLAUDE.md.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. Same hand-written parser style as the expression parser (BL-339); reuse its helpers, do not edit its files.

- 2026-12-18 (BL-340 run): Parsing/Select holds `SqlSelectParser` (the `ISqlSelectParser`; `Parse(sql)` for a whole SELECT) and one internal parser per part: `SqlWithClauseParser`, `SqlSelectCoreParser`, `SqlValuesParser`, `SqlResultColumnParser`, `SqlFromClauseParser`, `SqlJoinOperatorParser`, `SqlTableOrSubqueryParser`, `SqlAliasParser`, `SqlSubsetRefusals`. No Ast file was added; no production file outside Parsing/Select changed.
- Every gap in lang_select/lang_with was measured with the pinned sqlite3 3.50.4 shell (never 3.53.2): the join-word model (each of NATURAL LEFT RIGHT FULL OUTER INNER CROSS adds flags; inner with outer, or outer without a side, is `unknown join type: <words as written>`) agrees with all 798 one-to-three-word sequences, with and without ON; which of the 89 name keywords are implicit aliases (all but the join words and INDEXED); OVER is a keyword only after `)` and before `(` or a name, WINDOW only before `name AS`; ORDER BY/LIMIT before a compound operator (`ORDER BY clause should come after UNION ALL not before`) and none after a VALUES term; the VALUES row-size error and when it wins over a syntax error; 500 compound terms (a VALUES list counts as one); `duplicate WITH table name: <second name>` (ASCII case ignored); `a JOIN clause is required before ON/USING`.
- Refused, recorded in the library CLAUDE.md: a window `OVER`, the `WINDOW` clause, `WITH RECURSIVE` and `INDEXED BY`, each as `near "<keyword as written>": syntax error`. `NOT INDEXED` is taken and dropped (a planner hint with no effect on results).
- Left to a later stage: a NATURAL join with ON/USING parses, since SQLite refuses it only after the whole statement parses. An alias on a parenthesized join is wrapped as `(SELECT * FROM join) AS alias`; SQLite's own resolution of such an alias is irregular (x.b and t.b both resolve, x.* does not), so the evaluation stage decides.
- Outside touches (no Doing task touches them): the namespace `Snip.Csvkit.Sql.UnitTests.Parsing.Select` hides `ExpressionTrees.Select` inside `Parsing.Expressions`, so five calls in SqlInParserTests, SqlKeywordExpressionParserTests and SqlPrimaryParserTests now read `ExpressionTrees.Select(...)` (test files only, a qualification, no behaviour change); both CLAUDE.md files gained a Select entry, the library's condensed to stay under 8,192 characters with every fact kept.
- 228 new tests (1228 in the project, all green); Snip.Csvkit.Sql.UnitLibrary at 100% line and 100% branch coverage, worst CRAP 10, complexity at most 10; build with -warnaserror and dotnet format clean.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 507b21b0 fdf2f3cc 66aa4c95 f8e0fa2e.
- 2026-12-18: Doing -> Done. SqlSelectParser parses SQLite 3.50.4 SELECTs (joins, compounds, CTEs, VALUES, ORDER BY, LIMIT) with SQLite's errors; OVER, WINDOW, WITH RECURSIVE and INDEXED BY refused; 228 tests, 100% coverage

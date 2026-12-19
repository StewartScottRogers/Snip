---
id: BL-339
title: Define SQLite's SQL syntax tree and parse expressions
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-337]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Ast, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Ast, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Expressions, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Expressions]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-339 — Define SQLite's SQL syntax tree and parse expressions

## Goal

Ast/ holds the syntax tree records for statements and expressions, and Parsing/Expressions parses a SQLite expression into it.

## Context

Expressions are the core of every later stage. Source: sqlite.org lang_expr and the syntax diagrams (operator precedence, CASE, CAST, BETWEEN, IN with lists and subqueries, LIKE/GLOB/ESCAPE, IS [NOT] [DISTINCT FROM], COLLATE, function calls with DISTINCT and *, EXISTS, parameters). The tree for statements (SELECT, CREATE, INSERT, UPDATE, DELETE, DROP, BEGIN, COMMIT, ROLLBACK) is declared here as records only, so the statement parsers (separate tasks) and executors share it. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests parse each operator at its documented precedence and associativity (for example `1+2*3`, `a OR b AND c`, `NOT a = b`, `a || b + 1`) and compare the tree.
- [x] Unit tests cover CASE, CAST, BETWEEN, IN, LIKE with ESCAPE, GLOB, IS DISTINCT FROM, COLLATE, EXISTS, scalar subqueries and function calls.
- [x] A syntax error raises SqlException with SQLite's text (`near "x": syntax error`), pinned by tests.
- [x] Statement records for SELECT, CREATE TABLE/INDEX, INSERT, UPDATE, DELETE, DROP and transaction control exist in Ast/.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. A hand-written precedence-climbing parser over the lexer's tokens; no parser package.

- 2026-12-18 (BL-339 run): Ast/ holds value-equal records (SqlList<T> for lists) for every expression and for every statement BL-340/BL-341 need (SELECT with joins, compounds, CTEs; CREATE TABLE/INDEX with all constraints; INSERT with upserts and RETURNING; UPDATE; DELETE; DROP; BEGIN/COMMIT/ROLLBACK/SAVEPOINT/RELEASE), so those tasks add no Ast files. Parsing/Expressions has SqlTokenCursor (lazy, comment-skipping, SQLite's `near "x": syntax error` / `incomplete input`), SqlExpressionParser (precedence climbing over lang_expr section 2) and ISqlSelectParser, which BL-340 implements for subqueries. Behaviour the pages do not state was observed from the pinned sqlite3 3.50.4 shell (re-checked: every row agrees with the 3.53.2 shell first used): the 89 keywords usable as names, ESCAPE taking the comparison level, a BETWEEN lower bound with OR erroring at the token after it, FILTER only before `(`, `CAST(x AS)`, the ?NNN range error and RAISE's error. OVER is left at the cursor for BL-340 to refuse. The library's CLAUDE.md (outside touches; no Doing task touches it) gained Ast and Parsing/Expressions sections.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9a22d376 8f12ec52 c01c79a3 879e4786 f8e0fa2e.
- 2026-12-18: Doing -> Done. Ast/ declares expression and statement records; SqlExpressionParser parses SQLite 3.50.4 expressions with SQLite's syntax errors, 265 new tests, 100% line and branch coverage

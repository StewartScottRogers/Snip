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
completed:
---
# BL-339 — Define SQLite's SQL syntax tree and parse expressions

## Goal

Ast/ holds the syntax tree records for statements and expressions, and Parsing/Expressions parses a SQLite expression into it.

## Context

Expressions are the core of every later stage. Source: sqlite.org lang_expr and the syntax diagrams (operator precedence, CASE, CAST, BETWEEN, IN with lists and subqueries, LIKE/GLOB/ESCAPE, IS [NOT] [DISTINCT FROM], COLLATE, function calls with DISTINCT and *, EXISTS, parameters). The tree for statements (SELECT, CREATE, INSERT, UPDATE, DELETE, DROP, BEGIN, COMMIT, ROLLBACK) is declared here as records only, so the statement parsers (separate tasks) and executors share it. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests parse each operator at its documented precedence and associativity (for example `1+2*3`, `a OR b AND c`, `NOT a = b`, `a || b + 1`) and compare the tree.
- [ ] Unit tests cover CASE, CAST, BETWEEN, IN, LIKE with ESCAPE, GLOB, IS DISTINCT FROM, COLLATE, EXISTS, scalar subqueries and function calls.
- [ ] A syntax error raises SqlException with SQLite's text (`near "x": syntax error`), pinned by tests.
- [ ] Statement records for SELECT, CREATE TABLE/INDEX, INSERT, UPDATE, DELETE, DROP and transaction control exist in Ast/.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. A hand-written precedence-climbing parser over the lexer's tokens; no parser package.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9a22d376 8f12ec52 c01c79a3 879e4786 f8e0fa2e.

---
id: BL-407
title: Raise 'a JOIN clause is required before ON/USING' only before a token that can follow the FROM clause in its own statement
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-404]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select/SqlFromClauseParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select/SqlSelectCoreParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select/SqlSelectParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select/SqlTableOrSubqueryParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Select/SqlFromClauseParserTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-407 — Raise 'a JOIN clause is required before ON/USING' only before a token that can follow the FROM clause in its own statement

## Goal

An ON or USING after the first FROM source with no join gives `a JOIN clause is required before ON` (or `USING`) only before a token that can follow the FROM clause in the statement it sits in, and SQLite 3.50.4's syntax error at that token otherwise.

## Context

BL-404 made `SqlFromClauseParser.ConstraintWithoutJoinError` check the next token against one set, the union over every statement: join words and `,`, WHERE, GROUP, HAVING, ORDER, LIMIT, UNION, INTERSECT, EXCEPT, RETURNING, ON, `)`, `;` and end of input. The pinned sqlite3 3.50.4 shell's set depends on the statement (observed 2026-12-18, BL-404, every keyword and symbol probed):

- A SELECT (top level, subquery, CTE): join words, `,`, WHERE, GROUP, HAVING, ORDER, LIMIT, UNION, INTERSECT, EXCEPT, plus `;`/end at top level or `)` inside parentheses. `SELECT * FROM u ON 1 RETURNING` gives `near "RETURNING": syntax error`; `SELECT * FROM u ON 1 )` gives `near ")": syntax error`; `SELECT * FROM (SELECT * FROM u ON 1 ;` gives `near ";": syntax error`; `CREATE VIEW z AS SELECT * FROM u ON 1 ON` gives `near "ON": syntax error`.
- INSERT ... SELECT: the SELECT set plus ON and RETURNING (`INSERT INTO t SELECT * FROM u ON 1 )` gives `near ")": syntax error`).
- UPDATE ... FROM: join words, `,`, WHERE, RETURNING, `;`/end. `UPDATE t SET a = 1 FROM u ON 1 GROUP` (or ORDER, LIMIT) gives `near "GROUP": syntax error`.
- A parenthesized join `(u ON 1 ...`: join words, `,`, `)`. `SELECT * FROM (u ON 1 WHERE` gives `near "WHERE": syntax error`; `SELECT * FROM (u ON 1 ;` gives `near ";": syntax error`.

Snip gives the JOIN error for each of these. A fix passes the set that can follow (or the statement context) from `SqlSelectCoreParser`, `SqlSelectParser.ParseFrom` and `SqlTableOrSubqueryParser` into `SqlFromClauseParser`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Filed by BL-404.

Closed by BL-928 without building it, by the rule of ADR-0395: only the words of a syntax error differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `SqlFromClauseParserTests` pin the eight rows in Context, marked observed, and pass.
- `Snip.Csvkit.Sql.UnitLibrary` stays at 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build` is clean.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the words of a syntax error differ.

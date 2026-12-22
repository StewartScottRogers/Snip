---
id: BL-403
title: Make SqlSelectParser implement ISqlSelectClauseParser for the statement parser
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-340, BL-341]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select/SqlSelectParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Select/SqlSelectParserTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-403 — Make SqlSelectParser implement ISqlSelectClauseParser for the statement parser

## Goal

`SqlStatementParser.Parse(sql, new SqlSelectParser())` parses INSERT ... SELECT, WITH ... INSERT/UPDATE/DELETE and UPDATE ... FROM with the real SELECT parser.

## Context

BL-341 put the statement parser (`Parsing/Statements`) behind `ISqlSelectClauseParser`, which extends `ISqlSelectParser` with `ParseWith(cursor)` (at WITH, the common table expressions) and `ParseFrom(cursor)` (after FROM, the table source). BL-340's `SqlSelectParser` already has both as `SqlWithClauseParser.Parse(expressions)` and `SqlFromClauseParser.Parse(expressions)`; it only has to implement the interface and forward to them, so WITH RECURSIVE and INDEXED BY are refused the same way in every statement. See `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements/README.md`.

## Acceptance criteria

- [x] `SqlSelectParser` implements `ISqlSelectClauseParser`; unit tests in `SqlSelectParserTests` show `SqlStatementParser.Parse("WITH x AS (SELECT 1) DELETE FROM t", new SqlSelectParser())` and `UPDATE t SET a = 1 FROM u JOIN v USING (b)` give the expected trees, and `WITH RECURSIVE x AS (SELECT 1) DELETE FROM t` gives the SELECT parser's refusal text.
- [x] `Snip.Csvkit.Sql.UnitLibrary` stays at 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build` is clean.

## Notes

Filed by BL-341.

- 2026-12-18: `ParseWith`/`ParseFrom` forward to `SqlWithClauseParser`/`SqlFromClauseParser` over a new `SqlExpressionParser` on the given cursor. All new tests stay in `SqlSelectParserTests` (already in touches), so touches were not widened: INSERT ... SELECT (compound), WITH ... INSERT/UPDATE/DELETE, INSERT ... WITH ... SELECT, UPDATE ... FROM (join USING, subquery, comma), INSERT ... SELECT WHERE ... ON CONFLICT, and error rows, each measured with the pinned sqlite3 3.50.4 shell; WITH RECURSIVE and INDEXED BY are the subset's refusals (SQLite takes them).
- Found: `INSERT INTO t SELECT a, b FROM u ON CONFLICT DO NOTHING` is `near "DO": syntax error` in SQLite but `a JOIN clause is required before ON` here, a BL-340 FROM-clause ordering gap (also `SELECT * FROM u ON a b`). Not pinned; filed as BL-404.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 00aa9a46 b4460a58.
- 2026-12-18: Delivered; 1604 tests pass, library at 100% line and branch, worst CRAP 10. Filed BL-404.
- 2026-12-18: Doing -> Done. SqlStatementParser.Parse(sql, new SqlSelectParser()) parses INSERT ... SELECT, WITH ... INSERT/UPDATE/DELETE and UPDATE ... FROM with the real SELECT parser

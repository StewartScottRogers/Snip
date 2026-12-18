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
completed:
---
# BL-403 — Make SqlSelectParser implement ISqlSelectClauseParser for the statement parser

## Goal

`SqlStatementParser.Parse(sql, new SqlSelectParser())` parses INSERT ... SELECT, WITH ... INSERT/UPDATE/DELETE and UPDATE ... FROM with the real SELECT parser.

## Context

BL-341 put the statement parser (`Parsing/Statements`) behind `ISqlSelectClauseParser`, which extends `ISqlSelectParser` with `ParseWith(cursor)` (at WITH, the common table expressions) and `ParseFrom(cursor)` (after FROM, the table source). BL-340's `SqlSelectParser` already has both as `SqlWithClauseParser.Parse(expressions)` and `SqlFromClauseParser.Parse(expressions)`; it only has to implement the interface and forward to them, so WITH RECURSIVE and INDEXED BY are refused the same way in every statement. See `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements/README.md`.

## Acceptance criteria

- [ ] `SqlSelectParser` implements `ISqlSelectClauseParser`; unit tests in `SqlSelectParserTests` show `SqlStatementParser.Parse("WITH x AS (SELECT 1) DELETE FROM t", new SqlSelectParser())` and `UPDATE t SET a = 1 FROM u JOIN v USING (b)` give the expected trees, and `WITH RECURSIVE x AS (SELECT 1) DELETE FROM t` gives the SELECT parser's refusal text.
- [ ] `Snip.Csvkit.Sql.UnitLibrary` stays at 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build` is clean.

## Notes

Filed by BL-341.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 00aa9a46 b4460a58.

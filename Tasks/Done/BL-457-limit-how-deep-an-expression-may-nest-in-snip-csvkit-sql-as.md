---
id: BL-457
title: Limit how deep an expression may nest in Snip.Csvkit.Sql, as SQLite does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Expressions, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Expressions, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/SqlDeepStack.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements/SqlStatementParser.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session/SqlSession.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlSelectExecutor.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Documentation/Planning/Decisions/ADR-0178-csvkit-sql-counts-expression-depth-as-sqlite-and-parses-and-runs-on-a-deep-stack.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-457 — Limit how deep an expression may nest in Snip.Csvkit.Sql, as SQLite does

## Goal

An expression nested deeper than SQLite allows is a `SqlException` with SQLite's text in `Snip.Csvkit.Sql`, instead of a stack overflow that ends the process.

## Context

Found by BL-324. `SqlExpressionParser` and the evaluator recurse once per level with no limit. Measured in a Debug build on a 1 MB stack: about 420 nested parentheses, 700 to 1000 `NOT`s or 700 nested subqueries end the process, so `csvsql --query` with such text would crash. `limits.html` section 5: the expression depth limit is 1000. `Snip.Csvkit.Sqlite` already guards the text of a database file with `Reading/SqlNesting.cs` (ADR-0172). Oracle: the sqlite3 3.50.4 shell (Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md); no SQLite source is read.

## Acceptance criteria

- [x] Unit tests pin the message for an expression past the limit, observed from the sqlite3 3.50.4 shell, for parentheses, prefix operators, a left-to-right operator chain, nested calls and nested subqueries.
- [x] A unit test runs an expression at the limit on a thread with a 1 MB stack, parsed and evaluated.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

If 1000 levels do not fit a 1 MB stack, record the limit chosen in an ADR.

They fit once parsing and running moved to a thread with a deep stack (ADR-0178), so the limit is SQLite's 1000. `touches`
widened for that: every recursion had to be covered, SELECT and FROM nesting, long joins and WITH chains included. No task
in Doing held those files. BL-324's `SqlNesting` guard is left as it is; it is no longer needed against a crash.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: b2b15c97 a83b57d7 f8e0fa2e.
- 2026-12-22: Doing -> Done. Expression depth is limited as SQLite's, all recursion stops at 2500 levels, and SQL is parsed and run on a 128 MB stack.

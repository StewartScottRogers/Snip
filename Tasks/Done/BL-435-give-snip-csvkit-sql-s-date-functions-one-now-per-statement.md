---
id: BL-435
title: Give Snip.Csvkit.Sql's date functions one now per statement, and accept date(*)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-319]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/SqlFunctionCallEvaluator.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/DateTime, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Registry, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Evaluation, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/DateTime, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlReferenceCheck.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlExpressionRules.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select/SqlReferenceCheckTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements/SqlInsertRunTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session/SqlSessionTests.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-22
---
# BL-435 — Give Snip.Csvkit.Sql's date functions one now per statement, and accept date(*)

## Goal

Within one statement every `now` (and a missing time value, and `subsec` first) is the statement's one instant, the one `CURRENT_TIMESTAMP` shows, and `date(*)`, like `date()`, is accepted for the date and time functions.

## Context

Found by BL-319. `lang_datefunc.html` section 2: "The 'now' argument to date and time functions always returns exactly the same value for multiple invocations within the same sqlite3_step() call." The functions read `TimeProvider.GetUtcNow()` on every call, because `IScalarFunction.Invoke` is given no statement; `ISqlEvaluationScope.StatementTime` holds the instant and `SqlFunctionCallEvaluator` has the scope. Precedent for an optional function interface: `Functions/Aggregates/ICollatingAggregateFunction.cs`. Separately, the sqlite3 3.50.4 shell answers `date(*)` as `date()`, `unixepoch(*)` as `unixepoch()` and `strftime(*)` as NULL, while `char(*)` is `wrong number of arguments to function char()`; `SqlFunctionCallEvaluator` refuses `(*)` for every scalar function. Oracle: the 3.50.4 shell (Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md, ADR-0170); no SQLite source is read.

## Acceptance criteria

- [x] A unit test evaluates `datetime('now')`, `datetime()` and `CURRENT_TIMESTAMP` in a scope whose StatementTime differs from the functions' clock, and all three show the StatementTime.
- [x] Unit tests pin `date(*)`, `unixepoch(*)` and `strftime(*)` as the shell answers them, and `char(*)` still an error.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

The time zone stays the TimeProvider's `LocalTimeZone`.

- `touches` widened (no task in Doing names these files): `SqlReferenceCheck` and `SqlExpressionRules` also refused `(*)`, so `SELECT date(*)` and `DEFAULT (date(*))` would still have failed; two READMEs described the old clock; and the tests of each.
- Design: `IStatementTimeFunction`, an optional interface as `ICollatingAggregateFunction` is, gives a function the statement's time and lets it be called as `name(*)`. `SqlFunctionRegistry.TryFindScalar(name, count, isStar, ...)` is the one place that decides on a star.
- Context is wrong about `char(*)`: the sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, `--version` checked, 2026-12-22) answers it as `char()`, empty text, not an error. The criterion is met as written, by the existing row in `CharFunctionTests`, because this task leaves `char(*)` as it was; BL-576 corrects it and every other function that takes no arguments.

## Log

- 2026-12-21: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: bf52c9b3 91651996 f8e0fa2e.
- 2026-12-22: Doing -> Done. Every now in a statement is its StatementTime, and the date and time functions accept a star call as sqlite3 3.50.4 does

---
id: BL-585
title: Accept a star call of every Snip.Csvkit.Sql scalar function that takes no arguments
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-435]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Functions/Registry/SqlFunctionRegistry.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Evaluation, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlReferenceCheck.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements/SqlExpressionRules.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Evaluation/SqlFunctionCallEvaluatorTests.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Scalar, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Functions/Numeric]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-585 — Accept a star call of every Snip.Csvkit.Sql scalar function that takes no arguments

## Goal

`name(*)` calls every scalar function that takes no arguments exactly as `name()` does, as SQLite does: `char(*)` is empty text, `pi(*)` is pi.

## Context

Found by BL-435, which accepts `name(*)` for the date and time functions only (`IStatementTimeFunction`) and corrects its own premise that `char(*)` is an error. Measured on the sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip): `char(*)` is text `''`; `printf(*)` and `format(*)` are NULL; `pi(*)` is 3.14159265358979; `random(*)` is an INTEGER. These are `wrong number of arguments to function name()`: `abs(*)`, `length(*)`, `lower(*)`, `hex(*)`, `iif(*)`, `coalesce(*)`, `concat(*)`, `concat_ws(*)`, `max(*)`, `min(*)`, `sum(*)`, `group_concat(*)`, `timediff(*)`. So a star is a call with no arguments, whose count is then checked as usual. `SqlFunctionRegistry.TryFindScalar(name, count, isStar, ...)` is the one place that decides; it can lose `isStar`. Check that a function which rejects a count of 0 in `Invoke` (`SqlScalarArguments.RequireAtLeast`) still fails for a star over no rows as it does for `coalesce()`.

`CharFunctionTests` pins `char(*)` as an error and `SqlFunctionCallEvaluatorTests` pins `coalesce(*)` as one with a fake that takes any count: the first is wrong, the second needs a function that needs arguments.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: nobody calls these functions with a star in ordinary use. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin `char(*)`, `printf(*)`, `format(*)` and `pi(*)` as the 3.50.4 shell answers them, and `random(*)` as an INTEGER.
- Unit tests pin `abs(*)`, `coalesce(*)`, `concat(*)` and `max(*)` as `wrong number of arguments to function name()`.
- Snip.Csvkit.Sql.UnitLibrary meets the quality gates in `Measure-CodeQuality.ps1`: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): nobody calls these functions with a star in ordinary use.

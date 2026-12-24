---
id: BL-489
title: Refuse a join of more than 64 tables in Snip.Csvkit.Sql, as SQLite does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-457]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlFromCompiler.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Select/SqlCorePlan.cs, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Select]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-489 — Refuse a join of more than 64 tables in Snip.Csvkit.Sql, as SQLite does

## Goal

A SELECT, or an UPDATE's FROM clause with its table, joining more than 64 tables is `at most 64 tables in a join` in `Snip.Csvkit.Sql`, instead of running.

## Context

Found by BL-457, which added the parser's own limit (`too many FROM clause terms, max: 200`, ADR-0178). Observed from the sqlite3 3.50.4 shell: 64 subqueries joined by commas run and 65 are refused; parenthesized joins of 40 and 40 are refused too; UPDATE with 64 in FROM is refused, its own table counting; a missing table or column is reported first. `limits.html`, "Maximum Number Of Tables In A Join". No SQLite source is read.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: no ordinary query joins more than 64 tables. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin 64 and 65 tables, two parenthesized joins that come to more than 64, UPDATE ... FROM, and that a missing table and a missing column are reported first.
- The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): no ordinary query joins more than 64 tables.

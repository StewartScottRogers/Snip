---
id: BL-955
title: Find the rows a SQL UPDATE, DELETE or SELECT names by key without scanning the table in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-747]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution]
requirement: none
created: 2026-12-24
completed:
---
# BL-955 — Find the rows a SQL UPDATE, DELETE or SELECT names by key without scanning the table in Snip.Csvkit.Sql

## Goal

A statement whose WHERE sets the rowid, the INTEGER PRIMARY KEY or a unique key equal to a value finds its row at once, with the same rows, order and errors as now.

## Context

Found by BL-747 (ADR-0429). Every UPDATE, DELETE and SELECT evaluates WHERE for each row of its table. That shows once a trigger holds one: an INSERT of 2,048 rows whose AFTER INSERT trigger runs `UPDATE s SET q = q + 1 WHERE id = new.a` on a table of 1,024 rows takes 10 seconds (Release build, a busy computer), where sqlite3 3.50.4 takes 0.05. The time grows with the product, so 10,000 rows against 10,000 would take minutes: a hang in ordinary use. Start at `SqlUpdateRun.RowsOf`, `SqlDeleteRun` and `SqlCoreRun.RowsOf`; `SqlTable.FindRow` and `SqlUniqueIndex` already find a row by key. Measure first what one evaluation of WHERE costs, which looks high (about 5 microseconds). WHERE must still raise the errors it raises now.

## Acceptance criteria

- [ ] Unit tests pin that UPDATE, DELETE and SELECT by rowid, INTEGER PRIMARY KEY and a unique key give the rows, order and errors a scan gives, with values of other types, NULL, affinities and collations included, observed from the pinned sqlite3 3.50.4 shell.
- [ ] A test with a counting seam, not a clock, shows that the trigger above evaluates WHERE for a number of rows that does not grow with the table.
- [ ] The changed library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 2427392c 3df53455 d761f33b.

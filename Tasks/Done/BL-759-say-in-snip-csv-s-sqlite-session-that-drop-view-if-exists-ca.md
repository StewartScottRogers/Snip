---
id: BL-759
title: Say in snip csv's sqlite session that DROP VIEW IF EXISTS cannot drop a view that was not loaded
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-759 — Say in snip csv's sqlite session that DROP VIEW IF EXISTS cannot drop a view that was not loaded

## Goal

`DROP VIEW` of a view the database file holds but the session could not load says so, with IF EXISTS too, instead of succeeding and changing nothing.

## Context

Found by BL-739 from reading the code; it was not run. ADR-0311 gives a trigger that could not be loaded the message `cannot drop trigger r, which Snip could not
load from the database file` (`SqlCatalogue.NoteUnloadedTrigger`, `SqlDropRun.DropTrigger`). A view that could not be loaded (`SqliteDatabase.NotLoaded`)
has no such answer: `DROP VIEW IF EXISTS v` succeeds, and the file keeps the view.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a view that snip could not load shows it, and the file is left as it was. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin that `DROP VIEW v` and `DROP VIEW IF EXISTS v` of a view that was not loaded fail with a message that names it, and that the file keeps its bytes.
- The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a view that snip could not load shows it, and the file is left as it was.

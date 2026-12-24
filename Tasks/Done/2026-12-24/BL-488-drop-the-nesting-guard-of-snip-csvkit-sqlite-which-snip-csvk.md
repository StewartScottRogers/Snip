---
id: BL-488
title: Drop the nesting guard of Snip.Csvkit.Sqlite, which Snip.Csvkit.Sql now makes needless
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-457]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Reading, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Reading, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-488 — Drop the nesting guard of Snip.Csvkit.Sqlite, which Snip.Csvkit.Sql now makes needless

## Goal

`Snip.Csvkit.Sqlite` reads a schema whose expressions nest as deeply as `Snip.Csvkit.Sql` allows, and `Reading/SqlNesting.cs` is gone.

## Context

Found by BL-457. `SqlNesting` refuses schema text nested past 400 tokens because the Sql library once overflowed the stack; it now limits nesting itself and parses on a deep stack (ADR-0178), so the guard only refuses files SQLite reads, and its comment is out of date.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: no ordinary schema nests 400 deep, and the refusal has a message. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `SqlNesting` and its tests are removed, and a unit test reads a table whose CHECK is a chain of 999 operators from a thread with a 1 MB stack.
- A unit test pins the error for a schema nested past the Sql library's limits.
- ADR-0172 says which library limits nesting.
- The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): no ordinary schema nests 400 deep, and the refusal has a message.

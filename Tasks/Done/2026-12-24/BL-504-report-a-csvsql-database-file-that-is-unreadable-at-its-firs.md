---
id: BL-504
title: Report a csvsql database file that is unreadable at its first statement, as csvkit does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-499]
touches: [Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-504 — Report a csvsql database file that is unreadable at its first statement, as csvkit does

## Goal

`csvsql --db` on a file that is no database, or a damaged one, fails where csvkit does: at the first statement, with that statement on the error's `[SQL: ...]` line.

## Context

Found by BL-499. SQLite reads the file only when a statement runs, so csvkit has opened and read the first CSV file by then. `DatabaseConnectionRunner.Connect` reports the error at once and names no statement. The first statement is the first `--before-insert` piece; else, with `--overwrite` or `--create-if-not-exists`, SQLAlchemy's `PRAGMA main.table_info(...)`; else the CREATE TABLE; with `--no-create`, the INSERT; with no rows in any input, the first query. Confirm each in csvsql.py 2.2.0, agate-sql 0.7.3 and SQLAlchemy 2.1.10. sql2csv already names its query.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only when and with which statement a damaged database is reported differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin the error's text for each kind of first statement above, exit 1, and that the file is unchanged.
- A unit test pins that a missing CSV file is reported before an unreadable database.
- The library and its UnitTests twin meet the quality gates.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only when and with which statement a damaged database is reported differs.

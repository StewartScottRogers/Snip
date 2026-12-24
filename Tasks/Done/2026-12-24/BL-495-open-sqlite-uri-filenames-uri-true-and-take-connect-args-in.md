---
id: BL-495
title: Open SQLite URI filenames (uri=true) and take connect_args in csvkit's database connections
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-326]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-495 — Open SQLite URI filenames (uri=true) and take connect_args in csvkit's database connections

## Goal

A sqlite URL with `uri=true` opens the SQLite URI filename it holds, and `--engine-option connect_args` passes sqlite3's own arguments.

## Context

Found by BL-326, which refuses both with `NotImplementedError` (`SqliteUrl`, `EngineOptions`). SQLAlchemy 2.1.10 `dialects/sqlite/pysqlite.py` `create_connect_args` separates sqlite3's arguments from the URI's and joins the rest back to the filename, sorted; the filename's rules are sqlite.org's `uri.html` (`mode=ro|rw|rwc|memory`, `immutable`, `cache`, percent escapes). `mode=ro` must refuse a change and create no file. `connect_args` is a Python dict literal, which `PythonLiteral` does not evaluate yet. Without `uri=true` SQLAlchemy ignores other query arguments with a warning on standard error that names its own source file; decide what Snip prints.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: refused with a message, and only for rare connection URLs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin `sqlite:///file:x.db?mode=ro&uri=true`, `mode=rw` on a missing file, `mode=memory` and an unknown mode, each citing `uri.html`.
- Unit tests pin `connect_args {'timeout': 5}`, one with `uri` in it, and a name sqlite3.connect does not take.
- A unit test or an ADR pins what happens to a query argument that is ignored.
- Each library changed and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): refused with a message, and only for rare connection URLs.

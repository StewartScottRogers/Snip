---
id: BL-748
title: Run ATTACH and DETACH in Snip.Csvkit.Sql
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Ast/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Connections]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-748 — Run ATTACH and DETACH in Snip.Csvkit.Sql

## Goal

The session runs ATTACH and DETACH as SQLite 3.50.4 does, at least for `:memory:`, and names in an attached schema resolve.

## Context

BL-502 measured csvsql 2.2.0: `--before-insert "attach ':memory:' as aux"` works, and `--db-schema aux` then reaches the schema, as SQLAlchemy's `get_schema_names` lists it (`AgateSqlTableLoader.HasTable` knows only `main`). `snip csv csvsql` answers `near "attach": syntax error`. Attaching a file writes it too, so it goes through `SideEffectGate` (ADR-0213). Pages: sqlite.org `lang_attach.html`, `lang_detach.html`. Licence and oracle: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Filed by BL-502.

Closed by BL-928 without building it, by the rule of ADR-0395: refused with a message, and rare in a query over CSV files. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin ATTACH and DETACH, their errors, and names resolved across schemas, observed from the pinned sqlite3 3.50.4 shell.
- A unit test pins `--db-schema` naming an attached schema, or a task is filed for it.
- The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): refused with a message, and rare in a query over CSV files.

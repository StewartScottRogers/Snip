---
id: BL-747
title: Run SQLite triggers in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-739]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Ast/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements]
requirement: none
created: 2026-12-23
completed:
---
# BL-747 — Run SQLite triggers in Snip.Csvkit.Sql

## Goal

The session creates, keeps and fires triggers as SQLite 3.50.4 does, INSTEAD OF triggers on views included.

## Context

BL-502 measured csvsql 2.2.0: `--insert --create-if-not-exists` into a view with an INSTEAD OF INSERT trigger succeeds and the trigger's statements run, where `snip csv csvsql` answers `cannot modify v because it is a view`. The library has no CREATE TRIGGER, and the file reader leaves triggers in `NotLoaded` (ADR-0174; BL-473 decides what saving keeps). Loading a file's triggers into the session is a follow-up in Snip.Csvkit.Sqlite, to file from here. Page: sqlite.org `lang_createtrigger.html`. Licence and oracle: SQLite's documentation (public domain) and the pinned sqlite3 3.50.4 shell, tests saying "observed"; no SQLite source is read. Start at `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`.

## Acceptance criteria

- [ ] Unit tests pin BEFORE, AFTER and INSTEAD OF triggers for INSERT, UPDATE and DELETE, with OLD, NEW, WHEN, RAISE and what an error undoes, observed from the pinned sqlite3 3.50.4 shell.
- [ ] A unit test pins an INSERT into a view with an INSTEAD OF trigger.
- [ ] Unit tests pin that recursive triggers end as SQLite's do.
- [ ] The changed libraries and their UnitTests twins meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-502. BL-739 comes first: it answers DROP TRIGGER and refuses a write whose trigger would fire. This task replaces that refusal with running the trigger.

BL-739 (ADR-0311) already loads a file's triggers into the session, so that follow-up in Snip.Csvkit.Sqlite is not needed:
`SqlCatalogue.AddTrigger` and `RemoveTrigger` undo with the journal, `SqlTableOrView.Triggers` lists those of a table or view, and `SqlTrigger.Sql` is
the text to parse. `SqlTable.RequireNoTrigger` is the refusal to replace, called by the INSERT, UPDATE and DELETE runs. The loader checks a
trigger's name and table only, so its body may not parse. Observed: a BEFORE INSERT trigger runs even for a row OR IGNORE or
ON CONFLICT then skips; a DO UPDATE runs BEFORE INSERT, BEFORE UPDATE and AFTER UPDATE; REPLACE runs no DELETE trigger.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 51f4b3ef 45ed30a4 bf91aaab 5f9da278.

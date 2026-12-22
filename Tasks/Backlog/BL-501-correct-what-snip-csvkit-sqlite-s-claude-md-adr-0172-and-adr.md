---
id: BL-501
title: Correct what Snip.Csvkit.Sqlite's CLAUDE.md, ADR-0172 and ADR-0174 say of views
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-459]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Connections/SessionContents.cs, Documentation/Planning/Decisions/ADR-0172-snip-csvkit-sqlite-reads-a-database-file-whole-or-refuses-it.md, Documentation/Planning/Decisions/ADR-0174-snip-csvkit-sqlite-saves-a-database-by-replacing-its-file-whole.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-501 — Correct what Snip.Csvkit.Sqlite's CLAUDE.md, ADR-0172 and ADR-0174 say of views

## Goal

The library's `CLAUDE.md`, `SessionContents`' summary, ADR-0172 and ADR-0174 say that views are loaded and written back, as they are since BL-459.

## Context

BL-459 could not change `CLAUDE.md` and the ADRs because BL-332 held them. ADR-0182 has the decision. `CLAUDE.md` says that `NotLoaded` lists views and that the writer refuses them; `NotLoaded` now lists triggers, `sqlite_stat` tables and only the views the session cannot run or could not give back exactly. ADR-0172's and ADR-0174's Consequences say that a query on a view fails and that a file with a view is never saved; add a line to each that points to ADR-0182. `SessionContents` says it holds tables and indexes; it holds views too.

## Acceptance criteria

- [ ] No sentence in the four files says that every view is left out of a session or refused on saving.
- [ ] ADR-0172 and ADR-0174 each point to ADR-0182.
- [ ] The project's `CLAUDE.md` is at most 8,192 characters.

## Notes

None.

## Log

- 2026-12-22: Created.

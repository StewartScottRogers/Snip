---
id: BL-474
title: Keep auto-vacuum when Snip.Csvkit.Sqlite rewrites a database file
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-325]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing]
requirement: none
created: 2026-12-21
completed:
---
# BL-474 — Keep auto-vacuum when Snip.Csvkit.Sqlite rewrites a database file

## Goal

Saving a database file whose header sets auto-vacuum or incremental vacuum writes a file with the same setting.

## Context

Found by BL-325 (ADR-0174): the writer sets offsets 52 and 64 to 0, so the setting is lost on a rewrite. `fileformat2.html` 1.3.12 and 1.8: a file with auto-vacuum has pointer-map pages, starting at page 2, that name each page's kind and parent, and offset 52 holds the largest root page. `Writing/SqlitePageWriter` numbers the pages and `Writing/SqliteTreeWriter` writes children before their parents. Oracle: the sqlite3 3.50.4 shell's `PRAGMA integrity_check`, which checks the pointer map; no SQLite source is read.

## Acceptance criteria

- [ ] Unit tests rewrite a file with auto-vacuum and one with incremental vacuum and check offsets 52 and 64 and every pointer-map entry (1.8), over more than one pointer-map page.
- [ ] Notes record a one-off check that the sqlite3 3.50.4 shell's `PRAGMA integrity_check` and `PRAGMA auto_vacuum` accept rewritten files.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

None.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 29955c6b 1d0ea580 f8e0fa2e.

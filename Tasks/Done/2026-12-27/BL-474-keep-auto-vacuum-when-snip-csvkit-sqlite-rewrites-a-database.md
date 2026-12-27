---
id: BL-474
title: Keep auto-vacuum when Snip.Csvkit.Sqlite rewrites a database file
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-325]
touches: [Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/CLAUDE.md, Documentation/Planning/Decisions/ADR-0174-snip-csvkit-sqlite-saves-a-database-by-replacing-its-file-whole.md]
requirement: none
created: 2026-12-21
completed: 2026-12-27
---
# BL-474 — Keep auto-vacuum when Snip.Csvkit.Sqlite rewrites a database file

## Goal

Saving a database file whose header sets auto-vacuum or incremental vacuum writes a file with the same setting.

## Context

Found by BL-325 (ADR-0174): the writer sets offsets 52 and 64 to 0, so the setting is lost on a rewrite. `fileformat2.html` 1.3.12 and 1.8: a file with auto-vacuum has pointer-map pages, starting at page 2, that name each page's kind and parent, and offset 52 holds the largest root page. `Writing/SqlitePageWriter` numbers the pages and `Writing/SqliteTreeWriter` writes children before their parents. Oracle: the sqlite3 3.50.4 shell's `PRAGMA integrity_check`, which checks the pointer map; no SQLite source is read.

## Acceptance criteria

- [x] Unit tests rewrite a file with auto-vacuum and one with incremental vacuum and check offsets 52 and 64 and every pointer-map entry (1.8), over more than one pointer-map page.
- [x] Notes record a one-off check that the sqlite3 3.50.4 shell's `PRAGMA integrity_check` and `PRAGMA auto_vacuum` accept rewritten files.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

- Touches widened by the two `CLAUDE.md` files and ADR-0174, which said the setting is lost; no other task in Doing names them.
  No new ADR: ADR-0174's header table carries the change.
- One-off check, 2026-12-27, with the sqlite3 3.50.4 shell (sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, SHA3-256
  a17b6e4d58efd95ecda7a77aa2ec0be97022dd91dc8d08a7f827fe3d5993b719), nothing committed. Shell-made auto_vacuum=1 and =2
  files (page sizes 512 to 65536, UTF-8 and UTF-16, 150 and more tables, WITHOUT ROWID, AUTOINCREMENT, view, trigger,
  ANALYZE, overflow), each opened and saved: `PRAGMA integrity_check` ok, `PRAGMA auto_vacuum` unchanged, the dump with
  rowids equal; then DROP, DELETE, CREATE and `PRAGMA incremental_vacuum` in the shell, ok again. Two files with all
  tables dropped: ok, offset 52 = 1. A 1.1 GB file of 1024-byte pages, where page 1048578 takes the pointer map the
  lock-byte page would: ok after the rewrite, and again after deleting 60 rows and `incremental_vacuum`, which moved pages from past it.
## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 29955c6b 1d0ea580 f8e0fa2e.
- 2026-12-27: Doing -> Done. A rewrite keeps auto-vacuum and incremental vacuum, writing pointer-map pages with every root page first.

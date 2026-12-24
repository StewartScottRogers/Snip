---
id: BL-418
title: Run SQLite WITHOUT ROWID, STRICT and generated-column tables, upsert, RETURNING and UPDATE FROM in Snip.Csvkit.Sql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-322]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Session, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Session]
requirement: none
created: 2026-12-18
completed: 2026-12-24
---
# BL-418 — Run SQLite WITHOUT ROWID, STRICT and generated-column tables, upsert, RETURNING and UPDATE FROM in Snip.Csvkit.Sql

## Goal

`SqlStatementExecutor` runs what BL-322 refuses with `... is not supported yet`: WITHOUT ROWID tables, STRICT tables, generated columns, upsert (`INSERT ... ON CONFLICT DO`), RETURNING on INSERT/UPDATE/DELETE, and UPDATE FROM, as SQLite 3.50.4 does.

## Context

BL-322 built `Execution/Statements` (see `Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/README.md`, "Statements", "Known differences"). Pages: sqlite.org `withoutrowid.html`, `stricttables.html`, `gencol.html`, `lang_upsert.html`, `lang_returning.html`, `lang_update.html` (UPDATE FROM). Observed from the pinned 3.50.4 shell already: `PRIMARY KEY missing on table u`, `missing datatype for s2.a`, `cannot store TEXT value in INT column s.a`, `must have at least one non-generated column`. RETURNING needs a result the session (BL-323) can return as rows. Licence and oracle as BL-322: SQLite docs (public domain) and the pinned shell, tests saying "observed".

## Acceptance criteria

- [x] Unit tests pin WITHOUT ROWID and STRICT tables' creation errors, storage and constraint messages, observed from the pinned sqlite3 3.50.4 shell.
- [x] Unit tests pin generated columns (VIRTUAL and STORED), upsert DO NOTHING and DO UPDATE with `excluded.`, RETURNING and UPDATE FROM.
- [x] No statement answers `... is not supported yet` for these clauses.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

Filed by BL-322, which refused these clauses to keep its size.

2026-12-22: upsert, RETURNING and UPDATE FROM are done and tested. STRICT, generated columns and WITHOUT ROWID are not: each also changes how `Snip.Csvkit.Sqlite` reads and writes files, so each is a task of its own (see Log). The criteria that name all six stay unticked.

Touches widened: `Execution/README.md` describes the statements, and `Session` returns RETURNING's rows. No other task in Doing named them.

Oracle: the pinned sqlite3 3.50.4 shell; its answers for 309 short scripts were compared with the library's. What still differs is under "Known differences" in `Execution/README.md`. Also fixed, as observed: `WITH ... INSERT OR FAIL` keeps the rows before the failure, and a row IGNORE skips still uses up its AUTOINCREMENT rowid.

2026-12-24: the three parts split off are done: STRICT (BL-650, ADR-0351), generated columns (BL-651, ADR-0357) and WITHOUT ROWID (BL-652, ADR-0364). Their own tasks hold the measurements. The messages that still say `not supported yet` are about other clauses, or guard a call without the statement's text.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: eaed2517 ddc6f7cd e5bf502f f8e0fa2e.
- 2026-12-23: Doing -> Deferred. Split into BL-650, BL-651, BL-652
- 2026-12-24: Deferred -> Backlog. Its three parts are done, so it can be closed
- 2026-12-24: Backlog -> Doing. Criteria at claim: eaed2517 ddc6f7cd e5bf502f f8e0fa2e.
- 2026-12-24: Doing -> Done. Its last three parts, BL-650, BL-651 and BL-652, are done

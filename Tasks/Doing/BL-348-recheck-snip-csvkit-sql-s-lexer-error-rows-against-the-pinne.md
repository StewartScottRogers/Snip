---
id: BL-348
title: Recheck Snip.Csvkit.Sql's lexer error rows against the pinned SQLite 3.50.4 shell
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-337]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Lexing, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Lexing]
requirement: none
created: 2026-12-18
completed:
---
# BL-348 — Recheck Snip.Csvkit.Sql's lexer error rows against the pinned SQLite 3.50.4 shell

## Goal

Every lexer test row in Snip.Csvkit.Sql marked "observed" matches the pinned SQLite 3.50.4 shell, not the unpinned 3.53.2 one it was taken from.

## Context

BL-337 observed error wording (`unrecognized token: ...`) and token boundaries with a sqlite3 3.53.2 shell already on the machine. BL-338 then fetched the exact 3.50.4 tools (`sqlite-tools-win-x64-3500400.zip` from sqlite.org) and found the two releases differ elsewhere (REAL-to-text digits). Rerun every "observed" row in `Snip.Csvkit.Sql.UnitTests/Lexing` through 3.50.4 and also try `1e_5`, which hung 3.53.2. ADR-0153; the library's CLAUDE.md.

## Acceptance criteria

- [ ] Each "observed" row in `Snip.Csvkit.Sql.UnitTests/Lexing` cites SQLite 3.50.4, and any row whose bytes differed under 3.50.4 is corrected (the task Log lists them, or says none differed).
- [ ] `1e_5` is pinned from 3.50.4, or the Log records why it cannot be.
- [ ] The library still measures 100% line and branch coverage with no failing members.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 06d5a816 4cccb650 c1edcf5c.

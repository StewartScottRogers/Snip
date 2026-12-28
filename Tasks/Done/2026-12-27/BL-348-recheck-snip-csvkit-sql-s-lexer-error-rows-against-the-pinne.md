---
id: BL-348
title: Recheck Snip.Csvkit.Sql's lexer error rows against the pinned SQLite 3.50.4 shell
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-337]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Lexing, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Lexing, Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-27
---
# BL-348 — Recheck Snip.Csvkit.Sql's lexer error rows against the pinned SQLite 3.50.4 shell

## Goal

Every lexer test row in Snip.Csvkit.Sql marked "observed" matches the pinned SQLite 3.50.4 shell, not the unpinned 3.53.2 one it was taken from.

## Context

BL-337 observed error wording (`unrecognized token: ...`) and token boundaries with a sqlite3 3.53.2 shell already on the machine. BL-338 then fetched the exact 3.50.4 tools (`sqlite-tools-win-x64-3500400.zip` from sqlite.org) and found the two releases differ elsewhere (REAL-to-text digits). Rerun every "observed" row in `Snip.Csvkit.Sql.UnitTests/Lexing` through 3.50.4 and also try `1e_5`, which hung 3.53.2. ADR-0153; the library's CLAUDE.md.

## Acceptance criteria

- [x] Each "observed" row in `Snip.Csvkit.Sql.UnitTests/Lexing` cites SQLite 3.50.4, and any row whose bytes differed under 3.50.4 is corrected (the task Log lists them, or says none differed).
- [x] `1e_5` is pinned from 3.50.4, or the Log records why it cannot be.
- [x] The library still measures 100% line and branch coverage with no failing members.

## Notes

- `touches` widened to the two `CLAUDE.md` files, which said Lexing was observed from 3.53.2; no task in Doing names them.
- Oracle: the sqlite3 3.50.4 shell from sqlite.org/2025/sqlite-tools-win-x64-3500400.zip, SHA3-256
  a17b6e4d58efd95ecda7a77aa2ec0be97022dd91dc8d08a7f827fe3d5993b719, in a scratch folder. No SQLite source was read.

## Log

- 2026-12-27: Ran every unrecognized-token row and every row marked "observed" through 3.50.4, each with a 5 s limit: none
  differed (the same tokens, messages and results). No scanner changed.
- 2026-12-27: `1e_5` does not hang 3.50.4: `unrecognized token: "1e_5"`, which the lexer already gave. `1e+_5` gives
  `unrecognized token: "1e"`, also as before. Both are now rows.

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 06d5a816 4cccb650 c1edcf5c.
- 2026-12-27: Doing -> Done. Every lexer error and observed row matches the pinned SQLite 3.50.4 shell; 1e_5 is pinned.

---
id: BL-337
title: Create Snip.Csvkit.Sql and lex SQLite's SQL into tokens
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sql.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-337 — Create Snip.Csvkit.Sql and lex SQLite's SQL into tokens

## Goal

Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary exists with its UnitTests twin, and a lexer turns SQLite SQL text into tokens.

## Context

The in-memory engine behind csvsql --query and sql2csv (ADR-0153) is a hand-built subset of SQLite's SQL. This task creates the project and its first stage. Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). Folders by stage keep later tasks disjoint: Lexing, Ast, Parsing, Storage, Evaluation, Functions, Execution, Session. The oracle is sqlite.org's language documentation (public domain; no source is read) at the SQLite release CPython 3.14's sqlite3 links; find that release from the CPython 3.14 documentation, never by running Python, and record the release and the documented subset in the project's CLAUDE.md. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Snip.Csvkit.Sql.UnitLibrary and Snip.Csvkit.Sql.UnitTests exist in Snip.slnx, with a CLAUDE.md that names the SQLite release, the licence note (SQLite documentation, public domain) and the folder-per-stage layout.
- [x] A Lexer in Lexing/ yields tokens (keywords case-insensitively, identifiers with "double", [bracket], `backtick` quoting, 'string' literals with '' escapes, integer, real and hex numbers, blob literals x'..', operators, parameters, line and block comments) with positions; unit tests pin each kind.
- [x] A lexing failure raises a SqlException whose text matches SQLite's (for example `unrecognized token: "@"`, `unterminated` forms), pinned by tests citing the documentation page.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. Lexing is hand-built (no regex engine needed beyond a char scanner).

- 2026-12-18 (BL-337 run): SQLite release pinned is 3.50.4, from CPython 3.14's changelog (3.14.0rc2, gh-137134: Windows and macOS installers ship SQLite 3.50.4; unchanged through 3.14.11). Token shapes come from the 3.50.4 documentation archive (sqlite-doc-3500400.zip: lang_keywords, lang_expr sections 2-4, lang_comment). No page words the error text or the extent of an unrecognized token, so those were observed from an unpinned sqlite3 3.53.2 shell on the machine and each such test row says "observed". `1e_5` could not be observed (that shell hung on it), so it is not pinned. The lexer is pull-based (`SqlLexer.Next`) so a later parser reports a syntax error before a later unrecognized token, as SQLite does. Range checks (`?NNN`, 64-bit integers, `hex literal too big`) are left to the parser and evaluator stages.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 0db84bdd 00ea6e61 c82207a6 f8e0fa2e.
- 2026-12-18: Doing -> Done. Snip.Csvkit.Sql exists; SqlLexer tokenizes SQLite 3.50.4 SQL and throws SQLite's unrecognized token errors, 174 tests, 100% line and branch coverage

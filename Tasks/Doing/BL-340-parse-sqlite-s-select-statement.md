---
id: BL-340
title: Parse SQLite's SELECT statement
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-339]
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Parsing/Select, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Parsing/Select]
requirement: none
created: 2026-12-18
completed:
---
# BL-340 — Parse SQLite's SELECT statement

## Goal

Parsing/Select parses a full SELECT into the tree: columns and aliases, FROM with joins and subqueries, WHERE, GROUP BY, HAVING, compound operators, ORDER BY, LIMIT/OFFSET, DISTINCT, WITH common table expressions.

## Context

Source: sqlite.org lang_select and lang_with syntax diagrams. Window functions and RECURSIVE ctes are outside the subset (ADR-0153) and raise SQLite's syntax error text rather than parse. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests parse every clause above and compare the tree, including `JOIN ... ON/USING`, `NATURAL`, `LEFT [OUTER]`, `CROSS`, comma joins, `UNION [ALL]`/`INTERSECT`/`EXCEPT`, `LIMIT a, b` and `LIMIT a OFFSET b`.
- [ ] Malformed SELECTs raise SqlException with SQLite's text, pinned by tests.
- [ ] OVER (window) and WITH RECURSIVE are refused with the text the task records in the project CLAUDE.md.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text (StringBuilder, Rune), System.Globalization, System.Collections.Generic and System.Numerics (BigInteger) cover it; no SQL package exists or may be added, so the SQLite dialect behaviour is hand-built from sqlite.org's documentation. Same hand-written parser style as the expression parser (BL-339); reuse its helpers, do not edit its files.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: 507b21b0 fdf2f3cc 66aa4c95 f8e0fa2e.

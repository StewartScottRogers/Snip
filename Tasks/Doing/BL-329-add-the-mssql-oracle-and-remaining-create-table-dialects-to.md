---
id: BL-329
title: Add the mssql, oracle and remaining CREATE TABLE dialects to Snip.Csvkit.Agatesql
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-327]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Mssql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Oracle, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Other, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Mssql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Oracle, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Other]
requirement: none
created: 2026-12-18
completed:
---
# BL-329 — Add the mssql, oracle and remaining CREATE TABLE dialects to Snip.Csvkit.Agatesql

## Goal

Every remaining dialect csvsql's --dialect accepts (the list BL-336 records for the SQLAlchemy release, such as mssql, oracle and any others) has a self-registering file.

## Context

Source: agate-sql 0.7.3 and SQLAlchemy's DDL and type compilers for each dialect. A dialect csvsql lists but that SQLAlchemy cannot compile without a driver behaves as csvkit does; the task pins that from source. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin exact CREATE TABLE text for each remaining dialect and every column type, citing source lines.
- [ ] A unit test pins csvsql's dialect choice list equal to the registered dialect names.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text only.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 895a7472 393e6938 f8e0fa2e.

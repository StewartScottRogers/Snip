---
id: BL-329
title: Add the mssql, oracle and remaining CREATE TABLE dialects to Snip.Csvkit.Agatesql
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-327]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Mssql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Oracle, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Other, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Mssql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Oracle, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Other, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvsql.UnitTests/CsvsqlDialectChoicesTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-27
---
# BL-329 — Add the mssql, oracle and remaining CREATE TABLE dialects to Snip.Csvkit.Agatesql

## Goal

Every remaining dialect csvsql's --dialect accepts (the list BL-336 records for the SQLAlchemy release, such as mssql, oracle and any others) has a self-registering file.

## Context

Source: agate-sql 0.7.3 and SQLAlchemy's DDL and type compilers for each dialect. A dialect csvsql lists but that SQLAlchemy cannot compile without a driver behaves as csvkit does; the task pins that from source. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin exact CREATE TABLE text for each remaining dialect and every column type, citing source lines.
- [x] A unit test pins csvsql's dialect choice list equal to the registered dialect names.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text only.

csvsql's choices are mssql, mysql, oracle, postgresql and sqlite, so only mssql and oracle remained; there is no
`Dialects/Other`. `touches` widened by the library's CLAUDE.md (it named BL-329 as work to come) and by one new test
file in Csvsql.UnitTests, where the choice list can be compared with the registry; no task in Doing names either.
Both dialects were measured from csvkit 2.2.0's csvsql in ADR-0195's container on 2026-12-27.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 895a7472 393e6938 f8e0fa2e.
- 2026-12-27: Doing -> Done. mssql and oracle dialects ported; output matches csvsql 2.2.0 on every measured case

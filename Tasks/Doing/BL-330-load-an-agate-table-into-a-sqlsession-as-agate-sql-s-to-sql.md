---
id: BL-330
title: Load an agate table into a SqlSession as agate-sql's to_sql does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-327, BL-323]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Loading, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Loading]
requirement: none
created: 2026-12-18
completed:
---
# BL-330 — Load an agate table into a SqlSession as agate-sql's to_sql does

## Goal

Loading/ creates the table in a SqlSession (unless --no-create; IF NOT EXISTS; --overwrite drops first) and inserts its rows in --chunk-size batches with --prefix, as `Table.to_sql` does.

## Context

Source: agate-sql 0.7.3 `table.py` (to_sql, create, insert, how Decimal, Date, DateTime, Boolean, TimeDelta and Time values are bound, empty-row handling) and csvsql.py's use of it. The session API is from BL-323; the Sql project is the only dependency. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests load tables of every column type and read them back through SELECT, pinning the stored values and typeof() per type.
- [ ] Unit tests pin --no-create, --create-if-not-exists, --overwrite, --prefix (OR IGNORE) and chunking (rows per INSERT).
- [ ] Unit tests pin `table t already exists` when neither flag is given.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Globalization for invariant text of numbers and ISO dates.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-21: Backlog -> Doing. Criteria at claim: 4b5ac2f9 4b02e420 becec0e4 f8e0fa2e.

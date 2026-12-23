---
id: BL-328
title: Add the postgresql and mysql CREATE TABLE dialects to Snip.Csvkit.Agatesql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-327]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Postgresql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Mysql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Postgresql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Mysql]
requirement: none
created: 2026-12-18
completed:
---
# BL-328 — Add the postgresql and mysql CREATE TABLE dialects to Snip.Csvkit.Agatesql

## Goal

Dialects/Postgresql and Dialects/Mysql each hold one self-registering dialect, so csvsql -i postgresql and -i mysql print the CREATE TABLE text SQLAlchemy's compilers give.

## Context

Source: agate-sql 0.7.3 and SQLAlchemy's postgresql and mysql DDL compilers and type compilers at the release BL-336 records (DECIMAL/NUMERIC, VARCHAR, TIMESTAMP, DATE, TIME, INTERVAL versus the mysql fallbacks, BOOLEAN, identifier quoting, backtick quoting, ENGINE clauses if any). Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin exact CREATE TABLE text per dialect for every column type agate-sql maps, citing source lines.
- [ ] Unit tests pin identifier quoting for reserved words and names needing quotes, per dialect.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text only. Each dialect is its own file, no edits to shared files.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 311325e4 cb63388a f8e0fa2e.

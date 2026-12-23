---
id: BL-328
title: Add the postgresql and mysql CREATE TABLE dialects to Snip.Csvkit.Agatesql
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-327]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Postgresql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/Dialects/Mysql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Postgresql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests/Dialects/Mysql, Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-328 — Add the postgresql and mysql CREATE TABLE dialects to Snip.Csvkit.Agatesql

## Goal

Dialects/Postgresql and Dialects/Mysql each hold one self-registering dialect, so csvsql -i postgresql and -i mysql print the CREATE TABLE text SQLAlchemy's compilers give.

## Context

Source: agate-sql 0.7.3 and SQLAlchemy's postgresql and mysql DDL compilers and type compilers at the release BL-336 records (DECIMAL/NUMERIC, VARCHAR, TIMESTAMP, DATE, TIME, INTERVAL versus the mysql fallbacks, BOOLEAN, identifier quoting, backtick quoting, ENGINE clauses if any). Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin exact CREATE TABLE text per dialect for every column type agate-sql maps, citing source lines.
- [x] Unit tests pin identifier quoting for reserved words and names needing quotes, per dialect.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text only. Each dialect is its own file, no edits to shared files.

Measured as well as cited: csvkit 2.2.0 now runs in ADR-0195's container (image `snip-upstream-tests`), so every pinned statement
and quoted name was checked there with the real `csvsql -i postgresql` and `-i mysql` (or SQLAlchemy 2.1.10's compiler, where a
test says so). No database driver is needed to compile a CREATE TABLE, so nothing the task asks for was left unmeasured. Ten
command lines per dialect, among them one with every word of the four reserved-word lists as a column name, gave the same
stdout, stderr and exit code from `snip csv csvsql` on Windows and the real csvsql on Linux (stdout and stderr merged,
carriage returns removed). That comparison was run by hand; BL-520 owns csvsql's differential cases.

`touches` widened by two CLAUDE.md files whose text said these dialects were missing; no task in Doing named them.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 311325e4 cb63388a f8e0fa2e.
- 2026-12-22: Doing -> Done. csvsql -i postgresql and -i mysql print csvkit 2.2.0's CREATE TABLE text, checked against the real csvsql

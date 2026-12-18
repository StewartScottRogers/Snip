---
id: BL-327
title: Create Snip.Csvkit.Agatesql: CREATE TABLE statements for the sqlite dialect
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-336]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests, Snip.slnx]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-327 — Create Snip.Csvkit.Agatesql: CREATE TABLE statements for the sqlite dialect

## Goal

Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary turns an agate table's columns into a CREATE TABLE statement as agate-sql 0.7.3's `to_sql_create_statement` does, with the dialect model and registry and the sqlite dialect.

## Context

csvsql with no database prints this. Source: agate-sql 0.7.3 (`agatesql/table.py`: column type to SQLAlchemy type mapping, VARCHAR length from the longest value via --min-col-len and --col-len-multiplier, NOT NULL from absence of nulls unless --no-constraints, the UNIQUE constraint, table name handling, --db-schema) and, for the SQLite DDL compiler, SQLAlchemy at the release BL-336 records. Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). Dialects are one file each in Dialects/, registering themselves, so the later dialect tasks add files only. The dialect list csvsql accepts and the error argparse prints for an unknown one come from csvsql.py. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin the sqlite CREATE TABLE text (exact bytes, including line breaks and indentation as SQLAlchemy emits them) for a table with text, number, boolean, date, datetime, time and timedelta columns, nullable and not, each test citing the agate-sql or SQLAlchemy source line.
- [ ] Unit tests pin --no-constraints, --unique-constraint, --db-schema, --min-col-len, --col-len-multiplier and a table named as csvsql names it (file stem, `stdin`, --tables).
- [ ] A unit test shows a dialect added as one new file in Dialects/ is found without editing a central list.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text.StringBuilder and System.Globalization; no package may be added. SQLAlchemy's compiler is translated by hand only for what csvsql's types reach.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: fa4d8c89 73f49f7a af12b099 f8e0fa2e.

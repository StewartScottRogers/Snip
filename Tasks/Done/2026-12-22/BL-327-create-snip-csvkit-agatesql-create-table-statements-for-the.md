---
id: BL-327
title: Create Snip.Csvkit.Agatesql: CREATE TABLE statements for the sqlite dialect
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-336]
touches: [Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Agatesql.UnitTests, Snip.slnx, Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0157-csvsql-create-table-dialects-register-as-parts-of-one-partial-registry.md, Documentation/Planning/Decisions/README.md]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-327 — Create Snip.Csvkit.Agatesql: CREATE TABLE statements for the sqlite dialect

## Goal

Original/Csvkit/Snip.Csvkit.Agatesql.UnitLibrary turns an agate table's columns into a CREATE TABLE statement as agate-sql 0.7.3's `to_sql_create_statement` does, with the dialect model and registry and the sqlite dialect.

## Context

csvsql with no database prints this. Source: agate-sql 0.7.3 (`agatesql/table.py`: column type to SQLAlchemy type mapping, VARCHAR length from the longest value via --min-col-len and --col-len-multiplier, NOT NULL from absence of nulls unless --no-constraints, the UNIQUE constraint, table name handling, --db-schema) and, for the SQLite DDL compiler, SQLAlchemy at the release BL-336 records. Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). Dialects are one file each in Dialects/, registering themselves, so the later dialect tasks add files only. The dialect list csvsql accepts and the error argparse prints for an unknown one come from csvsql.py. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests pin the sqlite CREATE TABLE text (exact bytes, including line breaks and indentation as SQLAlchemy emits them) for a table with text, number, boolean, date, datetime, time and timedelta columns, nullable and not, each test citing the agate-sql or SQLAlchemy source line.
- [x] Unit tests pin --no-constraints, --unique-constraint, --db-schema, --min-col-len, --col-len-multiplier and a table named as csvsql names it (file stem, `stdin`, --tables).
- [x] A unit test shows a dialect added as one new file in Dialects/ is found without editing a central list.
- [x] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.Text.StringBuilder and System.Globalization; no package may be added. SQLAlchemy's compiler is translated by hand only for what csvsql's types reach.

- Sources read (licences recorded): agate-sql 0.7.3 `agatesql/table.py` and `tests/test_agatesql.py`; csvkit 2.2.0 `csvsql.py` and `tests/test_utilities/test_csvsql.py`; agate 1.14.2 `max_length.py`, `max_precision.py`, `has_nulls.py`, `utils.py`; SQLAlchemy 2.1.10 (`rel_2_1_10`) `sql/compiler.py`, `sql/schema.py`, `sql/sqltypes.py`, `sql/type_api.py`, `engine/default.py`, `dialects/sqlite/base.py`. Nothing was measured: csvkit has no binary (ADR-0066); csvkit's and agate-sql's own pinned outputs anchor the default-dialect tests.
- Found from source: `to_sql_create_statement` does not pass `min_col_len`/`col_len_multiplier` (table.py lines 329-330), and only `ingres`/`mysql` give text a length (line 199), so `--min-col-len`/`--col-len-multiplier` never change csvsql's printed sqlite text; the tests pin that, and pin the lengths at model level (`AgateSqlTable.Make` with `mysql`). agate has no Time type: the criterion's "time" column is csvkit's `time` column, a TimeDelta, rendered `DATETIME` (Interval's impl).
- Widened touches (no task in Doing touched them): `Snip.Csvkit.UnitLibrary/CLAUDE.md` gets SQLAlchemy's line in the shipped attribution, as Csvkit.md requires; ADR-0157 records the self-registering partial registry and that the default (no `--dialect`) dialect is this task's.
- For BL-328/BL-329: add `Dialects/<Name>/SqlDialectRegistry.<Name>.cs` calling `Register(...)` with subclassed compilers; `AgateSqlTable` already chooses BIT, DATETIME, DECIMAL(38, scale), VARCHAR lengths, TEXT and the dialect INTERVAL types. BL-331 can use `CsvsqlTableNames.ForThisPlatform` and `AgateSqlCreateStatement.Create`.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-18: Backlog -> Doing. Criteria at claim: fa4d8c89 73f49f7a af12b099 f8e0fa2e.
- 2026-12-18: Doing -> Done. Snip.Csvkit.Agatesql prints csvsql's CREATE TABLE for the default and sqlite dialects; dialects self-register (ADR-0157)

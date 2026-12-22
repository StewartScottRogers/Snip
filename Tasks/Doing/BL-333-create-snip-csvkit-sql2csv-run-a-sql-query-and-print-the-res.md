---
id: BL-333
title: Create Snip.Csvkit.Sql2csv: run a SQL query and print the result as CSV
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-326, BL-286, BL-448]
touches: [Original/Csvkit/Snip.Csvkit.Sql2csv.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sql2csv.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-18
completed:
---
# BL-333 — Create Snip.Csvkit.Sql2csv: run a SQL query and print the result as CSV

## Goal

Original/Csvkit/Snip.Csvkit.Sql2csv.UnitLibrary runs csvkit 2.2.0's sql2csv: --db (default sqlite://), --engine-option, --execution-option, --query, a FILE or standard input holding the SQL, -e, -H, and writes the result as CSV.

## Context

Source: csvkit 2.2.0 sql2csv.py and cli.py (override_flags, the default encoding utf-8, the query read from --query else FILE else stdin, header unless -H, rows through the CSV writer). Add the projects with .claude/skills/new-project/SKILL.md, register them in Snip.slnx, and give each its own CLAUDE.md (at most 8,192 characters). Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, returning the exit code, as CsvsortTool.Run does. Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests pin every sql2csv option in Documentation/Product/Upstreams/Csvkit.md and the removed common options being rejected as unknown (exit 2).
- [ ] Unit tests pin output bytes for a query on in-memory sqlite and on a database file built by the Sqlite fixture builder, with and without -H, NULL as empty, reals and blobs as Python's csv writer prints them.
- [ ] Unit tests pin the argparser.error texts (exit 2), -V printing `sql2csv 2.2.0`, a SQL error ending in csvkit's exception line and exit 1, and a non-sqlite --db.
- [ ] The library and its UnitTests twin meet the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30; `dotnet build <project> -warnaserror` is clean.

## Notes

BCL survey: System.IO, System.Text; CSV writing from Snip.Csvkit.Agate; engine from Snip.Csvkit.Sql and Snip.Csvkit.Sqlite.

- From BL-326: connect with `DatabaseConnection.Open(url, engineOptions, clock, new DiskSqliteFileStore())` in Snip.Csvkit.Sqlite (`Connections/README.md`, ADR-0179), with the `--engine-option` pairs as written; then `connection.Session`; then `connection.Close()` in a `finally`, or nothing reaches the file. `Open` throws `PythonException` ready for csvkit's handler (ImportError, ArgumentError, TypeError, OperationalError ...); a bare `SqlException` from `Open` (`file is not a database`) is what SQLAlchemy raises at the first statement, so word it with that statement (BL-456); one from `Close` (`cannot save database ...`) is Snip's own. sql2csv never commits, so do not call `Commit`: `Close` then keeps a CREATE TABLE and not an INSERT, as csvkit does. `--execution-option isolation_level AUTOCOMMIT` waits for BL-494.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: c05c6051 202074b7 ff0a831a f8e0fa2e.

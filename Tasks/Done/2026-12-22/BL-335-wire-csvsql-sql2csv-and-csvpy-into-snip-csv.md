---
id: BL-335
title: Wire csvsql, sql2csv and csvpy into snip csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-156, BL-332, BL-333, BL-334]
touches: [Original/Csvkit/Snip.Csvkit.UnitLibrary, Original/Csvkit/Snip.Csvkit.UnitTests, Original/Csvkit/Snip.Csvkit.Csvsql.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sql2csv.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/Writing, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Sqlite.UnitTests/Writing, CommandLine/Composition, Hosts/Mcp/Snip.Mcp, Hosts/Mcp/Snip.Mcp.UnitTests, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Csvkit.md, README.md, DOWNLOAD.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-335 — Wire csvsql, sql2csv and csvpy into snip csv

## Goal

snip csv csvsql, sql2csv and csvpy run the ported tools through Console, Api and Mcp instead of NotYetPorted.Report, and snip --ai-help csv documents them.

## Context

BL-156 registers eleven tools and answers these three through NotYetPorted.Report. This task replaces those three lines with one line per tool and extends CsvkitAiHelp: csvsql's and sql2csv's options, the sqlite-only database note, and csvpy's statement that Snip has no Python shell (ADR-0153). Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [x] Unit tests run snip csv with csvsql, sql2csv and csvpy and see each tool's own output and exit code.
- [x] BL-156's unit tests that expected NotYetPorted for these three are replaced, and a test pins that no csvkit tool answers through NotYetPorted any longer.
- [x] snip --ai-help lists csvsql, sql2csv and csvpy with their options, the sqlite-only note and the csvpy note.
- [x] Snip.Csvkit.UnitLibrary meets the coverage and complexity gates.


## Notes

BCL survey: none needed; registration lines only.
- `touches` widened for ADR-0183 (the MCP server reads database files but never creates or changes one) and the documents that still called commands unported; no task in Doing touches them.
- The refusal is `ReadOnlySqliteFileStore`; `CommandCatalogue.AllWithReadOnlyDatabaseFiles` is what the MCP server serves. The console and the .NET API write. What the server's other tools may write or run is BL-501.
- Checked with the real `snip csv` on Windows and in WSL (portable DLLs, .NET 10.0.15) on files in new temporary directories: create, insert, query back, an insert that failed after its first row, standard input, relative and absolute paths, names and text outside ASCII. Both printed the same bytes, and the sqlite3 3.50.4 shell read every file (`PRAGMA integrity_check` ok).

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0936657e 5dd705f8 6098345e 0253f8fd.
- 2026-12-22: Doing -> Done. snip csv runs all fourteen csvkit tools; the MCP server reads database files but never creates or changes one

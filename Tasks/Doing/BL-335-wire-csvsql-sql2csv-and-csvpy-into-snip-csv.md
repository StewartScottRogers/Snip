---
id: BL-335
title: Wire csvsql, sql2csv and csvpy into snip csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-156, BL-332, BL-333, BL-334]
touches: [Original/Csvkit/Snip.Csvkit.UnitLibrary, Original/Csvkit/Snip.Csvkit.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-335 — Wire csvsql, sql2csv and csvpy into snip csv

## Goal

snip csv csvsql, sql2csv and csvpy run the ported tools through Console, Api and Mcp instead of NotYetPorted.Report, and snip --ai-help csv documents them.

## Context

BL-156 registers eleven tools and answers these three through NotYetPorted.Report. This task replaces those three lines with one line per tool and extends CsvkitAiHelp: csvsql's and sql2csv's options, the sqlite-only database note, and csvpy's statement that Snip has no Python shell (ADR-0153). Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per part), ADR-0153 (this design). csvkit, agate and agate-sql are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source or SQLite's documentation with a unit test citing the source line or page.

## Acceptance criteria

- [ ] Unit tests run snip csv with csvsql, sql2csv and csvpy and see each tool's own output and exit code.
- [ ] BL-156's unit tests that expected NotYetPorted for these three are replaced, and a test pins that no csvkit tool answers through NotYetPorted any longer.
- [ ] snip --ai-help lists csvsql, sql2csv and csvpy with their options, the sqlite-only note and the csvpy note.
- [ ] Snip.Csvkit.UnitLibrary meets the coverage and complexity gates.


## Notes

BCL survey: none needed; registration lines only.

## Log

- 2026-12-18: Created (BL-158).
- 2026-12-22: Backlog -> Doing. Criteria at claim: 0936657e 5dd705f8 6098345e 0253f8fd.

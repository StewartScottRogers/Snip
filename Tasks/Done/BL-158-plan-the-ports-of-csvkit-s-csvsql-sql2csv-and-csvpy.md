---
id: BL-158
title: Plan the ports of csvkit's csvsql, sql2csv and csvpy
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-025]
touches: [Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-158 — Plan the ports of csvkit's csvsql, sql2csv and csvpy

## Goal

csvsql, sql2csv and csvpy each have a port plan and their part tasks on the board, so every csvkit tool is reached by snip csv.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. csvsql generates CREATE TABLE and INSERT statements per dialect (SQLAlchemy) and runs --query against an in-memory SQLite database by default; sql2csv runs a query on a database URL (default sqlite://); csvpy loads a CSV file and starts an interactive Python shell. No package may be added and no ADR may decide an upstream tool stays out: what the BCL lacks (a SQL parser and evaluator for SQLite's dialect, a SQLite file reader) is built by hand in its own Snip.Csvkit.<Part> library. Use port-architect, record the design in an ADR, and file the part tasks with the board script, one per new library, each touching only its own projects.

## Acceptance criteria

- [x] An ADR under Documentation/Planning/Decisions records how csvsql, sql2csv and csvpy are ported and the libraries they need.
- [x] Documentation/Product/Upstreams/Csvkit.md names the part library for csvsql, sql2csv and csvpy.
- [x] One Backlog task exists per new part library, plus the tasks that wire csvsql, sql2csv and csvpy into Snip.Csvkit.UnitLibrary.

## Notes

Design in ADR-0153. Filed BL-336 (SQLAlchemy licence), BL-337, BL-338, BL-339..BL-341, BL-316..BL-326 (Snip.Csvkit.Sql engine and Snip.Csvkit.Sqlite), BL-327..BL-330 (Snip.Csvkit.Agatesql), BL-331, BL-332 (csvsql), BL-333 (sql2csv), BL-334 (csvpy), BL-335 (wiring).

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 68c18001 dac86642 a4f6a798.
- 2026-12-18: Doing -> Done. csvsql, sql2csv and csvpy planned in ADR-0153 and 26 part tasks filed

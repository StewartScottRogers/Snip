---
id: BL-153
title: Port csvkit's csvstat into Snip.Csvkit.Csvstat
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-209, BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvstat.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvstat.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-153 — Port csvkit's csvstat into Snip.Csvkit.Csvstat

## Goal

Snip.Csvkit.Csvstat runs csvkit 2.2.0's csvstat (descriptive statistics per column): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvstat.py at tag 2.2.0 and the agate aggregations it calls (agate/aggregations/); --decimal-format is a Python %-format and grouping follows en_US. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvstat option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvstat.py (text on standard error, exit 2) and -V printing 'csvstat 2.2.0'.
- [x] Snip.Csvkit.Csvstat.UnitLibrary meets the coverage and complexity gates.

## Notes

- Entry point: `CsvstatTool.Run(arguments, standardInput, standardOutput, standardError)` for BL-156.
- agate's aggregations, `decimal` arithmetic and `timedelta` arithmetic were added to
  `Snip.Csvkit.Agate.UnitLibrary/Aggregations/` (ADR-0163); the locale is fixed at `en_US`.
- `--json` is written by csvstat's own small encoder, with its own `repr(float)` in `PythonFloatFormat`
  (agate's `PythonFloat` stays internal: making it public collides with csvjson's own `PythonFloat`).
  BL-315 can fold both into the shared `json` encoder.
- Not measured: csvkit has no binary, so every pinned output is derived from csvkit 2.2.0, agate 1.14.2 and
  CPython 3.14 source.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: dcd7e680 877bdf35 81cd12f8.
- 2026-12-18: Doing -> Done. csvstat ported with every option and error pinned from csvkit 2.2.0 source; Csvstat and Agate libraries at 100% line and branch coverage, CRAP at most 10

---
id: BL-150
title: Port csvkit's csvjson into Snip.Csvkit.Csvjson
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-209, BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvjson.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-150 — Port csvkit's csvjson into Snip.Csvkit.Csvjson

## Goal

Snip.Csvkit.Csvjson runs csvkit 2.2.0's csvjson (convert to JSON or GeoJSON): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvjson.py at tag 2.2.0 and agate's Table.to_json; JSON text must match Python json.dumps (separators, ensure_ascii, Decimal and date rendering). Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvjson option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvjson.py (text on standard error, exit 2) and -V printing 'csvjson 2.2.0'.
- [x] Snip.Csvkit.Csvjson.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 323657b4 00f6451d db2b7d59.
- 2026-12-18: Delivered by a Claude sub-agent. CsvjsonTool.Run (entry point for BL-156), CsvjsonArguments (parser and the six argparser.error checks), Table/ (agate's from_csv with sniffing, skip lines, deduplicated and letter names, inference; to_json keyed and newline-delimited; agate's warnings), Geo/ (GeoJsonGenerator and GeoJsonBounds), Json/ (CPython's json.loads C scanner and json.dump with default_str_decimal), Values/ (float repr, dict, truth, comparison, Decimal.normalize). 272 unit tests; Measure-CodeQuality: 100% line, 100% branch, 178 members, worst CRAP 10. Not measurable without Python or a csvkit binary: every pin is read from csvjson.py/cli.py 2.2.0, agate 1.14.2 and CPython 3.14 source; the install path in a warning line, RecursionError texts and the MemoryError for a huge --indent are the least certain.
- 2026-12-18: Doing -> Done. csvjson ported with every option, its six argparse errors and -V pinned; 100% line and branch coverage, worst CRAP 10

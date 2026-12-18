---
id: BL-154
title: Port csvkit's in2csv text formats into Snip.Csvkit.In2csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-209, BL-143]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-154 — Port csvkit's in2csv text formats into Snip.Csvkit.In2csv

## Goal

Snip.Csvkit.In2csv runs csvkit 2.2.0's in2csv for the csv, fixed, json, ndjson and geojson formats: format inference from the file extension, -s/--schema, -k/--key, its output bytes, error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/in2csv.py and csvkit/convert/ (fixed.py, geojs.py) at tag 2.2.0, agate's Table.from_json and from_csv. The xls, xlsx and dbf formats are BL-155's. Expose one entry point taking the arguments after the tool name, standard input, output and error, returning the exit code.

## Acceptance criteria

- [x] Unit tests convert a fixture of each of csv, fixed (with a schema), json (with and without -k), ndjson and geojson and pin the CSV.
- [x] Unit tests pin each argparser.error check in in2csv.py (text on standard error, exit 2) and -V printing 'in2csv 2.2.0'.
- [x] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

- Delivered as `In2csvTool.Run`, with agate's `Table`, `cast` of JSON values, CPython's `json` scanner and encoder, `fixed2csv` and `geojson2csv` translated into the project (the Agate library was outside `touches`). Warnings and the unported xls/xlsx/dbf formats are decided in ADR-0127 (a new ADR file and its index line, outside `touches`, which no task in Doing names).
- Not measurable: no csvkit binary; every pin cites the csvkit, agate or CPython source line. Standard input is sniffed by characters, not bytes (see the project CLAUDE.md).
- Tests: 198 in Snip.Csvkit.In2csv.UnitTests; Measure-CodeQuality: 100% line, 100% branch, 0 failing members, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 11686504 f9dfe6d9 5e23bed6.
- 2026-12-18: Doing -> Done. snip csv's in2csv converts csv, fixed, json, ndjson and geojson as csvkit 2.2.0 does, 100% covered

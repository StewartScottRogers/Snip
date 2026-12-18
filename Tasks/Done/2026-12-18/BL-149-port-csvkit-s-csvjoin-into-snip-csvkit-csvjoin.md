---
id: BL-149
title: Port csvkit's csvjoin into Snip.Csvkit.Csvjoin
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-209, BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvjoin.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvjoin.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-149 — Port csvkit's csvjoin into Snip.Csvkit.Csvjoin

## Goal

Snip.Csvkit.Csvjoin runs csvkit 2.2.0's csvjoin (SQL-like join on columns): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvjoin.py at tag 2.2.0 and agate's Table.join. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvjoin option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvjoin.py (text on standard error, exit 2) and -V printing 'csvjoin 2.2.0'.
- [x] Snip.Csvkit.Csvjoin.UnitLibrary meets the coverage and complexity gates.

## Notes

- Delivered by a Claude sub-agent. CsvjoinTool.Run(arguments, stdin, stdout, stderr) is the entry point for BL-156. Parts: CsvjoinArguments (parser and the three argparser.error checks plus the terminal check), CsvjoinInput (shared, closable standard input; lazy files; sniff samples), AgateTableReader (from_csv), AgateTable (Table.__init__, deduplicate, _fork), AgateTableJoin (Table.join), AgateTableCsv (to_csv, csvify), CsvjoinJoiner (join order), PythonEqualityKey (Python == for keys), PythonWarnings (agate warnings, ADR-0133).
- Not measurable without Python: every pin is read from csvjoin.py/cli.py 2.2.0 and agate 1.14.2 from_csv.py, join.py, to_csv.py, table/__init__.py, utils.py. 133 unit tests; Measure-CodeQuality: 100% line, 100% branch, worst CRAP 10.
- Gaps outside this task: -L accepts only en_US until BL-208 (others report NotSupportedException, exit 1); -z 0 keeps CPython's default limit (AgateCsvReader); a field-size error's type name is BL-259's. The agate Table port lives here (internal); BL-260 needs the same from_csv for csvformat and may move it to Snip.Csvkit.Agate.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: ff6770f2 e22b7d0c 589530a8.
- 2026-12-18: Doing -> Done. csvjoin ported with every option, its argparser errors and -V pinned; 100% coverage

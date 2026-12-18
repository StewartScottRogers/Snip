---
id: BL-152
title: Port csvkit's csvsort into Snip.Csvkit.Csvsort
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-209, BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvsort.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvsort.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-152 — Port csvkit's csvsort into Snip.Csvkit.Csvsort

## Goal

Snip.Csvkit.Csvsort runs csvkit 2.2.0's csvsort (sort rows by columns): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvsort.py at tag 2.2.0 and agate's Table.order_by (stable sort, nulls last). Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvsort option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvsort.py (text on standard error, exit 2) and -V printing 'csvsort 2.2.0'.
- [x] Snip.Csvkit.Csvsort.UnitLibrary meets the coverage and complexity gates.

## Notes

- Ported from csvkit 2.2.0 csvsort.py and cli.py and agate 1.14.2 Table.from_csv, Table.__init__, order_by, to_csv, utils (NullOrder: equal to another null, greater than every value) and warns. Every option of Csvkit.md is pinned in CsvsortToolTests on a small fixture, each case citing its source line; -V prints "csvsort 2.2.0"; the one argparser.error check (no input with a terminal) exits 2. Choices kept on purpose are listed in the project CLAUDE.md (warning file names relative to site-packages, the standard-input peek after -K, str.upper special casing, -u 2 floats).
- Found: CsvkitExceptionHandler prints AgateFieldSizeLimitException under its .NET name; csvsort maps it to agate.exceptions.FieldSizeLimitError itself. The shared handler (Snip.Csvkit.Arguments) is outside this task.
- Coverage: Measure-CodeQuality -Library Snip.Csvkit.Csvsort.UnitLibrary gives 100% line, 100% branch, 0 failing members, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: dccc51a7 9cc7010c fddb0ccb.
- 2026-12-18: Doing -> Done. snip csv's csvsort (Snip.Csvkit.Csvsort) sorts by inferred types with every csvsort option, pinned from csvkit 2.2.0 and agate 1.14.2 source

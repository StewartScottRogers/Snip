---
id: BL-146
title: Port csvkit's csvformat into Snip.Csvkit.Csvformat
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvformat.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-146 — Port csvkit's csvformat into Snip.Csvkit.Csvformat

## Goal

Snip.Csvkit.Csvformat runs csvkit 2.2.0's csvformat (convert to a custom output format): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvformat.py at tag 2.2.0. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvformat option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvformat.py (text on standard error, exit 2) and -V printing 'csvformat 2.2.0'.
- [x] Snip.Csvkit.Csvformat.UnitLibrary meets the coverage and complexity gates.

## Notes

- Ported as CsvformatTool.Run (entry point for BL-156, same shape as CsvcleanTool.Run) and CsvformatArguments (parser, override_flags ["I"], _extract_csv_writer_kwargs). Source: csvformat.py and cli.py at tag 2.2.0, read through a fetch; pinned in CsvformatToolTests (42 tests with CsvformatArgumentsTests).
- -U 2 (QUOTE_NONNUMERIC) reads through agate.Table.from_csv and TypeTester (BL-209, not done, and no task ports agate Table): it answers "not ported to snip yet" with exit 2 for now (ADR-0114), and BL-260 (depends on BL-146 and BL-209) ports it. Every other option, -U 0, 1, 3, 4 included, is pinned.
- csvformat.py itself has no argparser.error call; the argparse errors it can give (invalid -U choice, invalid int, the overridden --blanks as an unrecognized argument) are pinned, and -V prints "csvformat 2.2.0".
- Coverage: Measure-CodeQuality -Library Snip.Csvkit.Csvformat.UnitLibrary: line 100, branch 100, worst CRAP 10. Tests use in-memory files and fixed newlines only, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 34ea5aed a4105e03 79134767.
- 2026-12-17: Doing -> Done. snip csv csvformat's port runs every option but -U 2 (BL-260), pinned from csvkit 2.2.0's source

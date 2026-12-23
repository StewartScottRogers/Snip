---
id: BL-260
title: Port csvformat's --out-quoting 2 path (agate Table.from_csv with Number and Text inference)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-146, BL-209]
touches: [Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary/CsvformatNonNumericTable.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary/CsvformatTool.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitTests/CsvformatNonNumericTableTests.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitTests/CsvformatToolTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-260 — Port csvformat's --out-quoting 2 path (agate Table.from_csv with Number and Text inference)

## Goal

snip csv csvformat -U 2 (--out-quoting 2, QUOTE_NONNUMERIC) writes what csvkit 2.2.0 writes: the input read through agate.Table.from_csv with column types inferred by agate.TypeTester over [Number, Text], numbers unquoted and everything else quoted.

## Context

csvkit 2.2.0 csvkit/utilities/csvformat.py main(): when out_quoting == 2 it builds agate.Table.from_csv(self.input_file, skip_lines=self.args.skip_lines, column_types=self.get_column_types(), **self.reader_kwargs), writes table.column_names unless -E, then table.rows. get_column_types (cli.py) gives TypeTester(types=[Number(locale, null_values=DEFAULT_NULL_VALUES), Text(...)]) for out_quoting 2; BL-209 ports TypeTester and get_column_types. This task ports the part of agate 1.14.2's Table.from_csv and Table.__init__ csvformat needs (header row, -H letter names, empty and duplicate column names and the warnings agate writes for them, short rows padded with None, long rows' ValueError, skip_lines) and wires it into CsvformatTool, replacing the "not ported yet" answer BL-146 left for -U 2 (exit 2, text on standard error). Values written: Decimal as str(Decimal) unquoted, None quoted as "" (CPython _csv.c QUOTE_NONNUMERIC). Oracle: ADR-0066, source only (no csvkit binary); MIT, may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). Filed by BL-146.

## Acceptance criteria

- [ ] Unit tests pin csvformat -U 2 on a fixture with a number column, a text column, a null value and an empty field, with and without -E, -H and -K.
- [ ] Unit tests pin agate's column-name handling (empty and duplicate names) and a long row's ValueError under -U 2.
- [ ] Snip.Csvkit.Csvformat.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 150c441a fb83de48 79134767.

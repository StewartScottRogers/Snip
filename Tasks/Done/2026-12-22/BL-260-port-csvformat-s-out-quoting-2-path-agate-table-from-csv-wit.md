---
id: BL-260
title: Port csvformat's --out-quoting 2 path (agate Table.from_csv with Number and Text inference)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-146, BL-209]
touches: [Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary/CsvformatNonNumericTable.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary/CsvformatTool.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitTests/CsvformatNonNumericTableTests.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitTests/CsvformatToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Csv/PythonText.cs, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Csv/PythonTextTests.cs, Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests/CsvformatDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0119-csvformat-answers-out-quoting-2-as-not-ported-until-agate-tables.md]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-260 — Port csvformat's --out-quoting 2 path (agate Table.from_csv with Number and Text inference)

## Goal

snip csv csvformat -U 2 (--out-quoting 2, QUOTE_NONNUMERIC) writes what csvkit 2.2.0 writes: the input read through agate.Table.from_csv with column types inferred by agate.TypeTester over [Number, Text], numbers unquoted and everything else quoted.

## Context

csvkit 2.2.0 csvkit/utilities/csvformat.py main(): when out_quoting == 2 it builds agate.Table.from_csv(self.input_file, skip_lines=self.args.skip_lines, column_types=self.get_column_types(), **self.reader_kwargs), writes table.column_names unless -E, then table.rows. get_column_types (cli.py) gives TypeTester(types=[Number(locale, null_values=DEFAULT_NULL_VALUES), Text(...)]) for out_quoting 2; BL-209 ports TypeTester and get_column_types. This task ports the part of agate 1.14.2's Table.from_csv and Table.__init__ csvformat needs (header row, -H letter names, empty and duplicate column names and the warnings agate writes for them, short rows padded with None, long rows' ValueError, skip_lines) and wires it into CsvformatTool, replacing the "not ported yet" answer BL-146 left for -U 2 (exit 2, text on standard error). Values written: Decimal as str(Decimal) unquoted, None quoted as "" (CPython _csv.c QUOTE_NONNUMERIC). Oracle: ADR-0066, source only (no csvkit binary); MIT, may be translated (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). Filed by BL-146.

## Acceptance criteria

- [x] Unit tests pin csvformat -U 2 on a fixture with a number column, a text column, a null value and an empty field, with and without -E, -H and -K.
- [x] Unit tests pin agate's column-name handling (empty and duplicate names) and a long row's ValueError under -U 2.
- [x] Snip.Csvkit.Csvformat.UnitLibrary meets the coverage and complexity gates.

## Notes

- agate's Table was already ported by BL-286, so this task wires it. `touches` widened: the writer quoted a Decimal because PythonText.IsNumber did not know it as a number (CPython's PyNumber_Check does); the others are the csvformat CLAUDE.md, ADR-0119's outcome and a -U 2 differential test. No other task in Doing named them.
- The differential test ends Inconclusive on a PC without a csvkit binary; Docker was not running, so the container run (ADR-0195) was not made.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 150c441a fb83de48 79134767.
- 2026-12-22: Doing -> Done. csvformat -U 2 writes through agate's table, pinned from csvkit 2.2.0's source; gates pass; not compared with a real csvkit

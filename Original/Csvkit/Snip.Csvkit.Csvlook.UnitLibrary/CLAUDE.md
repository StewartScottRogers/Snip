# Snip.Csvkit.Csvlook.UnitLibrary

csvlook: read a CSV file into an agate table with inferred column types and print it as a
Markdown-compatible, fixed-width table. Part of the csvkit port behind `snip csv`. The entry point is
`CsvlookTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source and licences

Translated from csvkit 2.2.0's `csvkit/utilities/csvlook.py` and `csvkit/cli.py`; agate 1.14.2's
`agate/table/__init__.py`, `agate/table/from_csv.py`, `agate/table/print_table.py`, `agate/utils.py`,
`agate/config.py` and `agate/warns.py` (csvkit and agate are MIT, see `Snip.Csvkit.UnitLibrary/CLAUDE.md`);
Babel 2.17.0's `babel/numbers.py` (`format_decimal`, `NumberPattern.apply`); and CPython 3.14's
`repr(float)` and `warnings` format (PSF License Version 2, see `Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md`).
Babel is under the **BSD 3-Clause licence**, confirmed on 2026-12-18 from `LICENSE` at tag v2.17.0:
"Copyright (c) 2013-2025 by the Babel Team, see AUTHORS for more information." Whatever ships this
library carries that notice, its three conditions and its disclaimer. No csvkit binary runs in a lane, so
every pinned output is a unit test that cites the source line (`tests/test_utilities/test_csvlook.py`'s
cases are among them).

## Parts

- `CsvlookArguments`: the parser (no `override_flags`) and the one `argparser.error` text.
- `CsvlookTool`: `run` and `main`: BOM, the terminal check, the types (`CsvkitColumnTypes`), the table and the print.
- `AgateCsvTable`: `Table.from_csv`: `-K`, the sniff sample, the merged dialect, the header and `row_limit`.
- `AgateTable` and `AgateColumnNames`: `Table.__init__`, `letter_name` and `deduplicate`.
- `AgateTablePrinter` and `AgateTablePrintLimits`: `print_table` with agate's default characters.
- `AgateNumberFormat`: `max_precision`, `make_number_formatter` and Babel's `format_decimal` in `en_US`.
- `PythonCodePointText`, `PythonSlice`, `PythonFloatText`, `PythonWarning`: the Python behaviour they need.

## Kept on purpose (ADR-0140)

- Warnings are written as CPython writes them, with agate's module path relative to its install folder.
- With `-K`, standard input's sniff sample starts after the 8,192-byte chunks the skipped lines took.
- Numbers print with `en_US` symbols; `-L` with another locale fails until BL-208 ports it.
- A `-u 2` float is typed and cast through its `repr`.
- Upstream quirks are kept: `--max-rows` limits reading, so the row of ellipses never appears; a negative
  `--max-precision` raises `IndexError` in Babel; a value quantize cannot hold in 28 digits raises
  `InvalidOperation`; a negative `--max-columns` slices names from the end and breaks every row at once.
- agate's `FieldSizeLimitError` reports under the Agate library's exception class name until BL-259.

# Snip.Csvkit.In2csv.UnitLibrary

in2csv: convert other tabular formats to CSV. Part of the csvkit port behind `snip csv`. The entry point is
`In2csvTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code; an
overload takes a `CsvkitToolEnvironment` and a `TimeProvider` (for relative dates in type inference).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/in2csv.py`, `csvkit/convert/__init__.py`, `fixed.py` and
`geojs.py`, agate 1.14.2's `Table.__init__`, `from_csv`, `from_json`, `from_object`, `to_csv`,
`utils.parse_object`, `utils.deduplicate` and each data type's `cast` and `csvify`, and CPython 3.14's
`str` and `repr` of the values, all MIT or PSF (its `json` is in `Snip.Csvkit.Agate`, ADR-0224; see
`Snip.Csvkit.UnitLibrary/CLAUDE.md` and `Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md`). Outputs are
pinned in unit tests that cite the source line; those of `Xls/` were measured from the real in2csv in the
container of ADR-0195. `In2csvDifferentialTests` runs xls, xlsx and dbf files beside it there.

`Excel/` translates agate-excel 0.4.3's `table_xlsx.py` and openpyxl 3.1.5's read-only loader; `Dbf/`
translates agate-dbf 0.2.4's `table.py` and dbfread 2.0.7 (ADR-0145). All are MIT; whatever ships this
library keeps their notices:

> agate-excel and agate-dbf: Copyright (c) 2017 and 2016 Christopher Groskopf and contributors.
> openpyxl: Copyright (c) 2010 openpyxl. dbfread: Copyright (c) Ole Martin Bjørndalen / UiT The Arctic
> University of Norway. Each under the MIT License.

`Xls/` translates agate-excel's `table_xls.py` and, from xlrd 2.0.2, `compdoc.py` and the parts of `book.py`,
`sheet.py`, `formatting.py`, `biffh.py` and `xldate.py` that lead to a cell's value (ADR-0223). xlrd is under two
BSD licences, whose full text is `Xls/xlrd-LICENSE.txt`; whatever ships this library keeps it:

> xlrd: Portions copyright (c) 2005-2009, Stephen John Machin, Lingfo Pty Ltd. All rights reserved.
> Copyright (c) 2001 David Giffin. All rights reserved.
> This product includes software developed by David Giffin <david@giffin.org>.

## Parts

- `In2csvArguments`: the parser (`override_flags = ['f']`), `guess_format`, and the format choice with its
  three `argparser.error` checks.
- `In2csvTool`: `run` and `main` (`--add-bom`, the format, the schema, `get_column_types`, `--write-sheets`).
- `In2csvConversion`: which converter a format goes to, and the `-I` copy path.
- `In2csvBinaryConversion`: xls, xlsx and dbf, `-n` and `--write-sheets` for the first two; `In2csvFiles` opens files
  with Python's errors (`PythonOpenError`) and writes a sheet's, whose failure is `PythonWriteError` (no path in it);
  `SystemPathFollowing` (in `Snip.Csvkit.Arguments`) follows `..` in a sheet file's path as the system does (ADR-0305).
- `Table/`: `CsvTableReader` (the `-I` copy, and `from_csv` through agate's shared reader),
  `In2csvValueStr` (`str()` of every value a table holds, which agate's `AgateValueCast` is given), and
  Python's `bytes` repr, `time` and `int`/`float` text. agate's `Table`, `cast` and warnings (ADR-0127)
  are `Snip.Csvkit.Agate.UnitLibrary/Table` (ADR-0151).
- `Excel/`: the xlsx package, styles, cells, worksheets and `from_xlsx`. `Dbf/`: the dBASE table, field
  parsers and memo files.
- `Xls/`: `XlsCompoundFile` (the OLE2 file) gives `XlsRecordReader` the workbook stream; `XlsWorkbook` reads the
  globals and `XlsSheetReader` each sheet's records into an `XlsSheet`; `XlsTableReader` is `from_xls`.
- `Json/`: `from_json` (`JsonTableReader`), and `str`, `repr` and truth of decoded values (`PythonValues`), which
  xls column names use too. `json.loads`, `json.dumps` and `repr(float)` are `Snip.Csvkit.Agate`'s (ADR-0224).
- `Fixed/`: `fixed2csv` and `SchemaDecoder`. `GeoJson/`: `geojson2csv`.

## Kept on purpose

- Values from JSON keep their Python type (int, `Decimal`, bool, float for `NaN`), so type inference sees
  what agate sees: a JSON `1` or `true` makes a Boolean column, `2.0` stays `2.0` as a Number.
- An xls file is hostile input: every chain, offset and count is bounded, by the file's own size or by `XlsLimits`.
  Keep it so when porting more records. ADR-0223 lists those bounds and what of xlrd is not ported.
- xlrd's warnings go to standard output, before the CSV, as `logfile=sys.stdout` sends them.
- After the first, tables of one `--write-sheets` call on an xls take their types from the cells, not from
  inference: `from_xls` drops the type tester once it is used.
- With `--write-sheets` and a text format, the output is written, then `BadZipFile` (for `-`) or
  `UnboundLocalError` ends the run, as csvkit's code reaches openpyxl or an unassigned `tables`.
- `--write-sheets` files are UTF-8 with the platform's newline; an XML parse error's message is .NET's;
  a dbf memo file is looked for as `.fpt`, `.FPT`, `.dbt`, `.DBT`; record length 0 does not loop (ADR-0145).
- Delegates built in a method are cached by the compiler behind a branch the coverage gate counts:
  table-driven parsers live in a static initialiser (`DbfFieldParser`), and regexes are `Regex` fields,
  since source-generated ones are counted too.
- Sniffing standard input takes its first `-y` characters; csvkit peeks that many bytes, which differs
  only for non-ASCII text.
- A JSON file's text is read through `CsvkitInputFile`, which removes NUL characters as `LazyFile`'s
  iteration does; csvkit's `read()` keeps them. JSON may not hold a raw NUL anyway.
- Nesting deeper than 1000 arrays or objects raises `RecursionError`, standing for CPython's stack limit.

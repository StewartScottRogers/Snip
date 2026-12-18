# Snip.Csvkit.In2csv.UnitLibrary

in2csv: convert other tabular formats to CSV. Part of the csvkit port behind `snip csv`. The entry point is
`In2csvTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code; an
overload takes a `CsvkitToolEnvironment` and a `TimeProvider` (for relative dates in type inference).

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/in2csv.py`, `csvkit/convert/__init__.py`, `fixed.py` and
`geojs.py`, agate 1.14.2's `Table.__init__`, `from_csv`, `from_json`, `from_object`, `to_csv`,
`utils.parse_object`, `utils.deduplicate` and each data type's `cast` and `csvify`, and CPython 3.14's
`json` (`Lib/json/decoder.py`, `encoder.py` and the C scanner `Modules/_json.c`), all MIT or PSF (see
`Snip.Csvkit.UnitLibrary/CLAUDE.md` and `Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md`). No csvkit binary runs in
a lane, so every pinned output is a unit test that cites the source line.

## Parts

- `In2csvArguments`: the parser (`override_flags = ['f']`), `guess_format`, and the format choice with its
  three `argparser.error` checks.
- `In2csvTool`: `run` and `main` (`--add-bom`, the format, the schema, `get_column_types`, `--write-sheets`).
- `In2csvConversion`: which converter a format goes to, and the `-I` copy path.
- `Table/`: agate's `Table` (`AgateTable`), `cast` of non-string values (`AgateValueCast`), `from_csv`
  with sniffing (`CsvTableReader`) and Python's warning output (`AgateWarnings`, ADR-0127).
- `Json/`: CPython's `json.loads` and `json.dumps`, `repr`/`str` of decoded values, and `from_json`.
- `Fixed/`: `fixed2csv` and `SchemaDecoder`. `GeoJson/`: `geojson2csv`.

## Kept on purpose

- Values from JSON keep their Python type (int, `Decimal`, bool, float for `NaN`), so type inference sees
  what agate sees: a JSON `1` or `true` makes a Boolean column, `2.0` stays `2.0` as a Number.
- `xls`, `xlsx` and `dbf` end in `NotImplementedError` until BL-155 ports them (ADR-0127).
- With `--write-sheets` and a text format, the output is written, then `BadZipFile` (for `-`) or
  `UnboundLocalError` ends the run, as csvkit's code reaches openpyxl or an unassigned `tables`.
- Sniffing standard input takes its first `-y` characters; csvkit peeks that many bytes, which differs
  only for non-ASCII text.
- A JSON file's text is read through `CsvkitInputFile`, which removes NUL characters as `LazyFile`'s
  iteration does; csvkit's `read()` keeps them. JSON may not hold a raw NUL anyway.
- Nesting deeper than 1000 arrays or objects raises `RecursionError`, standing for CPython's stack limit.

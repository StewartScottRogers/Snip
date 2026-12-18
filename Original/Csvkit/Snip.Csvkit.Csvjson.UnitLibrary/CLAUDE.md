# Snip.Csvkit.Csvjson.UnitLibrary

csvjson: convert CSV to JSON and GeoJSON. Part of the csvkit port behind `snip csv`. The entry point is
`CsvjsonTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code; an
overload takes a `CsvkitToolEnvironment` and a `TimeProvider` for tests.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvjson.py` and `csvkit/cli.py`, agate 1.14.2's
`agate/table/from_csv.py`, `agate/table/to_json.py`, `agate/utils.py` and `agate/csv_py3.py` (`Sniffer`),
and CPython 3.14's `Lib/json/encoder.py`, `Modules/_json.c` (the C scanner), `Lib/_pydecimal.py`
(`normalize`) and `Objects/floatobject.c`, all MIT or PSF (see `Snip.Csvkit.UnitLibrary/CLAUDE.md`). No
csvkit binary and no Python run in a lane, so every pinned output is a unit test that cites the source.

## Parts

- `CsvjsonArguments`: the parser and the six `argparser.error` checks, in csvjson.py's order.
- `CsvjsonTool`: `main`. `--stream` with `-I`, `--snifflimit 0` and no `-K` reads rows straight from the
  CSV reader; everything else goes through an agate table.
- `Table/`: `AgateTableReader` (`Table.from_csv`: skip lines, sniff, header, deduplicated and letter
  column names, inference unless `-I`, the row-length check), `AgateTableJson` (`Table.to_json`, keyed and
  newline-delimited), `AgateWarning` (the warnings agate raises, as `warnings` prints them).
- `Geo/`: `GeoJsonGenerator` (csvjson's GeoJSON, plain and `--stream`) and `GeoJsonBounds` (`--no-bbox`
  off). `--geometry` values go through `Json/PythonJsonDecoder` (`json.loads`).
- `Json/`: `json.loads` and `json.dump(ensure_ascii=False, default=default_str_decimal)`, with CPython's
  exact error texts and positions.
- `Values/`: the Python semantics the above need: `float()`/`repr(float)`, dict key order, truth values,
  `==`/`<`/`>` across int, float and str, code points, `str(Decimal.normalize())`.

## Kept on purpose

- csvkit's quirks are kept: the GeoJSON column offset is `zero_based` itself (0 or 1); `if lon and lat`
  writes no geometry for a zero coordinate, and the bounding box then fails with
  `TypeError: argument of type 'NoneType' is not a container or iterable`; `--null-value` swallows the
  FILE after it; keyed output uses `str(Decimal.normalize())` (`100` becomes `1E+2`); output that is not
  `--stream` ends without a newline; a `timedelta` value raises `TypeError` after the text before it.
- A warning is printed as `agate/<file>.py:<line>: <Category>: <message>` and its source line. The
  install path before `agate/` cannot be measured, so it is left out.
- Standard input is sniffed from what CPython's `TextIOWrapper` would have peeked (8,192-character
  chunks, a 65,536-byte peek), as csvkit's `-K` on standard input does.
- `RecursionError` texts (deep `--geometry` JSON, a string as coordinates) follow CPython 3.14's source;
  a too-large `--indent` raises `MemoryError` where `' ' * n` would not fit in a .NET string.

# Snip.Csvkit.Csvstat.UnitLibrary

csvstat: descriptive statistics per column. Part of the csvkit port behind `snip csv`. The entry point is
`CsvstatTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvstat.py` and `csvkit/cli.py` (MIT, see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`), and CPython 3.14's `Lib/locale.py` (`format_string`), `Objects/unicodeobject.c`
(`PyUnicode_Format`, `repr(str)`), `Python/pystrtod.c` (`PyOS_double_to_string`) and `Lib/json/encoder.py`
(PSF, see `Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md`). No csvkit binary runs in a lane, so every pinned output is a
unit test that cites the source line.

## Parts

- `CsvstatArguments`: the parser (no `override_flags`) and what `main` reads (`-y -1` is no limit, `--freq-count 0`
  is the default 5, the statistic flags asked for).
- `CsvstatOperations`: `OPERATIONS`, each statistic's name, label and agate aggregation.
- `CsvstatStatistics`: `_calculate_stat` (any `PythonException` gives `None`), `get_type`, `get_unique`, `get_freq`.
- `Reports/`: `print_stats` and `print_one` (text), `print_csv` (agate's `DictWriter`), `print_json` and `_rows`.
- `Formatting/`: `format_decimal` over `locale.format_string` (`PythonLocaleFormat`), the `%` operator
  (`PythonPercentFormat`), `%e %f %g` (`PythonFloatFormat`) and `repr(str)` (`PythonStringRepr`).
- Reading, the aggregations and `decimal` arithmetic are `Snip.Csvkit.Agate.UnitLibrary` (`Table/`, `Aggregations/`).

## Kept on purpose

- The locale is `en_US` whatever `LANG` says (ADR-0163): `,` groups by three, `.` is the point.
- `--json` uses this library's own encoder for the values csvstat's rows hold, until BL-315 shares CPython's.
- An `--indent` past an index-sized integer raises `OverflowError`; one that fits but would exhaust memory in
  Python is attempted.
- A `%` conversion's error index and `%c` count UTF-16 code units, not code points, past the BMP.
- A warning names its agate module relative to `site-packages`, as in csvsort.

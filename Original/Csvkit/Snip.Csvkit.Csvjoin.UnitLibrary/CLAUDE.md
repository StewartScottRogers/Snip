# Snip.Csvkit.Csvjoin.UnitLibrary

csvjoin: read every file into an agate table with inferred column types, then join them on `-c` key
columns (inner by default, `--left`, `--right` or `--outer`) or, without `-c`, on row number. Part of
the csvkit port behind `snip csv`. The entry point is
`CsvjoinTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvjoin.py` and `csvkit/cli.py`, and agate 1.14.2's
`agate/table/from_csv.py`, `table/__init__.py`, `table/join.py`, `table/to_csv.py`, `utils.py`
(`deduplicate`, `letter_name`), `warns.py` and the data types' `csvify` (all MIT; see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`), with CPython 3.14's `warnings` and `io` behaviour (PSF). No
csvkit binary runs in a lane, so every pinned output is a unit test that cites the source line.

## Parts

- `CsvjoinArguments`: the parser (`override_flags = ['f']`, `FILE ...` defaulting to `-`, `-c`,
  `--outer`, `--left`, `--right`, `-y` default 1024, `-I`) and `main`'s `argparser.error` checks.
- `CsvjoinTool`: `run` and `main` in order: `--add-bom`, the terminal check, opening every file
  (standard input's `reconfigure` fails at once for an unknown `-e`; a file fails only when read),
  the argument checks, reading each table and closing its file, the join, the write.
- `CsvjoinInput`: one opened file. Standard input is one object for every `-` or empty path; once its
  table is read it is closed, so a second `-` fails as CPython does (`peek of closed file`, or
  `I/O operation on closed file.`).
- `AgateTableReader`: `from_csv` (skip lines, sniff, explicit reader options over the sniffed dialect,
  header row). `AgateTable`: `Table.__init__` (names made unique, letter names, cast rows) and `_fork`.
  `AgateTableJoin`: `Table.join`. `AgateTableCsv`: `to_csv` with `csvify`. `CsvjoinJoiner`: the join order.
- `PythonEqualityKey`: join keys compare as Python's `==` and `hash` do (`1 == 1.0 == True`, a NaN
  equals nothing, aware datetimes compare in UTC, a date never equals a datetime).
- `PythonWarnings`, `PythonWarningSite`: agate's warnings on standard error, each shown once per text
  and line (CPython's default action); `-H` ignores `Column names not specified`.

## Kept on purpose

- A warning names agate's file from the package directory (`agate/utils.py:272: ...`), since the install
  path in front of it differs per machine (ADR-0133).
- Standard input's sniffing sample is `peek` of the bytes `TextIOWrapper` has not taken, counted in
  8,192-byte chunks once `-K` skipped a line, so short skipped input sniffs an empty sample and warns.
- `-L` takes only the locales `AgateNumberLocale` has ported (BL-208); another is reported as
  `NotSupportedException` with exit 1.
- With `-z 0` the reader keeps CPython's default limit, as csvstack does (`AgateCsvReader` reads 0 as unset).
- `--zero` changes nothing: csvjoin calls `match_column_identifier` without the column offset.

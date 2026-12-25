# Snip.Csvkit.Csvpy.UnitLibrary

csvpy up to the Python shell: refuse standard input, open the file, load it as an `agate.csv.reader`,
a `DictReader` (`--dict`) or an `agate.Table` (`--agate`), failing exactly as csvkit fails; then, where
csvkit would start IPython or `code.interact`, write
`csvpy: Snip does not embed a Python interpreter, so there is no shell to start.` to standard error and
exit 1 (ADR-0153). This is permanent, not `NotYetPorted`: Snip runs no Python and launches no process.
Part of the csvkit port behind `snip csv`. The entry point is
`CsvpyTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvpy.py` and `csvkit/cli.py` (`LazyFile`, `run`,
`_open_input_file`, `skip_lines`, `get_column_types`), agate 1.14.2's `csv_py3.py` and
`table/from_csv.py`, and CPython 3.14's `Lib/csv.py` (`DictReader`), `Modules/_csv.c` (`dialect_new`)
and `Python/getargs.c` (`error_unexpected_keyword_arg`), all MIT or PSF (see
`Snip.Csvkit.UnitLibrary/CLAUDE.md`). No csvkit binary runs in a lane, so every pinned output is a unit
test that cites the source line.

## Parts

- `CsvpyArguments`: the parser (`override_flags = ['l', 'zero', 'add-bom']`; `--dict`, `--agate`,
  `--no-number-ellipsis`, `-y`, `-I`) and what `main` reads (`-y -1` is no limit; the
  `get_column_types` arguments).
- `CsvpyFileOpening`: what `self.input_file.name` does to the `LazyFile`: the file is opened (not read),
  then the codec is looked up; on standard input, `sys.stdin.reconfigure`'s codec lookup.
- `CsvpyTool`: the order csvkit runs in: argparse (exit 2), standard input's codec then the
  `csvpy cannot accept input as piped data via STDIN.` error (exit 2), the file's open, then the load.
  The reader, `DictReader` and table come from `Snip.Csvkit.Agate.UnitLibrary` (ADR-0151); `--agate` reads
  the table as csvsort does, warnings included.

## What each mode reads

- The default and `--dict` read nothing but the `-K` lines: a malformed or wrongly encoded file loads,
  and only the dialect is validated. `--dict` with `-H` fails with CPython's
  `TypeError: this function got an unexpected keyword argument 'header'`, because csvkit passes
  `header=False` on to `csv.reader`.
- `--agate` reads the whole file, so every error `Table.from_csv` raises surfaces.
- `--no-number-ellipsis` only sets an agate option the shell would see; it has no visible effect.
- The welcome text csvkit builds for the shell is not printed.

## Kept on purpose

- When `-K` skips lines, the whole file is read and decoded (`CsvkitInputFile`), where Python's
  `readline` decodes only its first 8,192-byte chunk: a decoding error past that chunk is reported
  here and not by csvkit.
- A name the system cannot open is `PythonOpenError`'s error (ADR-0184), a directory on Windows included (ADR-0304);
  a name holding NUL is `ValueError: embedded null character` (`embedded null byte` off Windows), and a blank one a missing file (ADR-0300).

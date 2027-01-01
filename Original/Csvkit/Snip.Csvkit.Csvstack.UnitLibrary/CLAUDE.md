# Snip.Csvkit.Csvstack.UnitLibrary

csvstack: stack up the rows of several CSV files under the union of their headers, optionally with a
grouping column (`-g`, `-n`, `--filenames`). Part of the csvkit port behind `snip csv`. The entry point
is `CsvstackTool.Run(arguments, standardInput, standardOutput, standardError)`, returning the exit code.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Source

Translated from csvkit 2.2.0's `csvkit/utilities/csvstack.py` and `csvkit/cli.py`, agate 1.14.2's
`agate/csv_py3.py` (`DictWriter`) and CPython 3.14's `Lib/csv.py` (`DictWriter`), all MIT or PSF (see
`Snip.Csvkit.UnitLibrary/CLAUDE.md` and `Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md`). No csvkit binary
runs in a lane, so every pinned output is a unit test that cites the source line.

## Parts

- `CsvstackArguments`: the parser (`override_flags = ['f', 'L', 'I']`, `FILE ...` defaulting to `-`) and
  the one `argparser.error` check (one `-g` value per file).
- `CsvstackStacker`: `main`'s two passes. The first reads every header (with `-H`, only the first file's
  first row); the second reopens each file and writes its rows.
- `CsvstackInput`: one opened file, read on from where the last read stopped. Standard input is one shared
  object for every `-` or empty path, and keeps CPython's `TextIOWrapper` state: a second first-pass open
  fails with `io.UnsupportedOperation` once its buffer holds text, and it is closed after its rows are
  stacked (and after the first pass for an empty path), so a later read fails with
  `ValueError: I/O operation on closed file.`
- `AgateCsvDictWriter` (in `Snip.Csvkit.Agate.UnitLibrary/Csv`): agate's `DictWriter`; a row longer than its file's header raises
  `ValueError: dict contains fields not in fieldnames: None`, as csvkit does.

## Kept on purpose

- Upstream quirks are kept: with `-H`, standard input's first row is written back without its group.
- `--filenames` takes `os.path.basename` as the running platform's CPython does: on Windows `ntpath`'s (`NtPath.Split`), so `\` and a
  drive or UNC share end the directory too; elsewhere what follows the last `/`.
- With `-H`, `-z 0` keeps CPython's default limit, because `AgateCsvReader` reads 0 as unset (csvkit sets
  the global limit to 0).
- `PythonBufferedOutput`: standard output is held until more than 131,072 characters are waiting, as CPython holds a
  redirected `sys.stdout`. Without it `csvstack b.csv out.csv > out.csv` stacked `b.csv`'s rows twice, where csvkit 2.2.0
  reads `out.csv` still empty (measured, BL-993). Past the buffer csvkit reads its own rows and writes them again without
  end; snip reads the file once, so it ends (`KnownDifferences.txt`). Keep the buffer, and do not flush between files.

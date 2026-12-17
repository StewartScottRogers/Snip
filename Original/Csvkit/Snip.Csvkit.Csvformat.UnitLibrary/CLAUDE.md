# Snip.Csvkit.Csvformat.UnitLibrary

csvformat: change delimiters, quoting and line endings. Part of the csvkit port behind `snip csv`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What is here

A C# translation of csvkit 2.2.0's `csvkit/utilities/csvformat.py` (MIT, see
`Snip.Csvkit.UnitLibrary/CLAUDE.md` for the notices it carries):

- `CsvformatTool.Run`: the entry point `snip csv csvformat` calls, taking the arguments after the
  tool's name, standard input, output and error (and optionally a `CsvkitToolEnvironment`), and
  returning the exit code: 0, 1 when an exception ended the run, 2 for an argument error.
- `CsvformatArguments`: the parser (common options less the `--blanks` group) and
  `_extract_csv_writer_kwargs`.

## Rules

- No csvkit binary runs in a lane (ADR-0066): every pinned output cites the source it was read from.
- `-U 2` answers "not ported to snip yet" (exit 2) until BL-260 ports agate's table path (ADR-0114).
- Input opening, codecs and the exception handler belong to `Snip.Csvkit.Arguments`; the CSV
  reader and writer to `Snip.Csvkit.Agate`.

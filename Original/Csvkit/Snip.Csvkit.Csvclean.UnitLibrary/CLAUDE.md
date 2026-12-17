# Snip.Csvkit.Csvclean.UnitLibrary

csvclean: report and fix malformed rows. Part of the csvkit port behind `snip csv`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What is here

A C# translation of csvkit 2.2.0's `csvkit/utilities/csvclean.py` and `csvkit/cleanup.py` (MIT, see
`Snip.Csvkit.UnitLibrary/CLAUDE.md` for the notices it carries):

- `CsvcleanTool.Run`: the entry point `snip csv csvclean` calls, taking the arguments after the
  tool's name, standard input, output and error (and optionally a `CsvkitToolEnvironment`), and
  returning the exit code: 0, 1 when errors were found or an exception ended the run, 2 for an
  argument error.
- `CsvcleanArguments`: the parser (common options less `-L` and the `--blanks` group) and the two
  `argparser.error` checks.
- `RowChecker`, `ShortRowJoiner`, `CleanupError`, `RowCheckerOptions`: `cleanup.py`.

## Rules

- No csvkit binary runs in a lane (ADR-0066): every pinned output cites the source lines or the
  2.2.0 test (`tests/test_utilities/test_csvclean.py`) it was read from.
- Keep csvkit's own bugs: `--join-short-rows` with `--length-mismatch` (or `-a`) raises
  `ValueError: list.remove(x): x not in list` once a join succeeds, as 2.2.0 does.
- Input opening, codecs and the exception handler belong to `Snip.Csvkit.Arguments` (ADR-0091,
  ADR-0083), not here.

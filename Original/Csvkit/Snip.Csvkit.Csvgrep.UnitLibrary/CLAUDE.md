# Snip.Csvkit.Csvgrep.UnitLibrary

csvgrep: filter rows by column values or patterns. Part of the csvkit port behind `snip csv`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## What is here

- `CsvgrepTool.Run`: the entry point (arguments after the tool name, standard input, output and
  error; returns the exit code), which BL-156 registers in `CsvkitCommand`. Translates `csvkit/utilities/csvgrep.py`.
- `CsvgrepArguments`: the parser and `main`'s `argparser.error` checks.
- `RowFilter`: `FilteringCSVReader` from `csvkit/grep.py` with `header=False`.
- `MatchFile`: `-f`, opened as argparse's `FileType('r')` would, read as UTF-8 (ADR-0120).
- `PythonRegex` and `PythonRegexTranslation`: CPython 3.14's `re` parser checks and a
  translation to .NET (ADR-0120). Gaps left are BL-261. `Compile` passes the translation through
  `LazyRepetitionRewriter` (`Shared/DotNetRegex`), without which .NET can throw while matching (ADR-0483).

## Licence

csvkit is MIT (see `Snip.Csvkit.UnitLibrary/CLAUDE.md`). `PythonRegexTranslation` follows
CPython's `Lib/re/_parser.py` at v3.14 (PSF License Version 2, "Copyright (c) 2001 Python
Software Foundation; All Rights Reserved"), as `Snip.Csvkit.Arguments` follows `argparse`;
whatever ships it carries that notice too.

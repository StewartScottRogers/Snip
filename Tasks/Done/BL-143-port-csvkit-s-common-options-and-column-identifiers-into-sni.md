---
id: BL-143
title: Port csvkit's common options and column identifiers into Snip.Csvkit.Arguments
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-140, BL-142]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Common, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Snip.Csvkit.Arguments.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Snip.Csvkit.Agate.UnitLibrary.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-143 — Port csvkit's common options and column identifiers into Snip.Csvkit.Arguments

## Goal

Snip.Csvkit.Arguments gives every csvkit tool the CSVKitUtility base: the common options with override_flags, the reader and writer dialect built from them, -K line skipping, -n column listing, column identifiers and the exception handler's messages and exit 1.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Covers csvkit/cli.py (_init_common_parser, _extract_csv_reader_kwargs, _extract_csv_writer_kwargs, _install_exception_handler, skip_lines, print_column_names, get_rows_and_column_names_and_column_ids, match_column_identifier, parse_column_identifiers, make_default_headers, additional_input_expected, _expand_args on Windows) and csvkit/exceptions.py. Builds on BL-142's parser and BL-140's dialect types; lands in the Common/ folders only.

## Acceptance criteria

- [x] Unit tests pin each common option's parsing and the override_flags that remove it.
- [x] Unit tests pin parse_column_identifiers for names, 1-based and --zero indices, ranges, -C exclusion and the ColumnIdentifierError text for an unknown name and an out-of-range index.
- [x] Unit tests pin the exception handler's '<Type>: <message>' line, the UnicodeDecodeError message naming the encoding, and exit 1; and '%3i: %s' -n listing with and without --zero.
- [x] Unit tests pin --add-bom, -l/--linenumbers and -K/--skip-lines.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- Plan: translate csvkit 2.2.0's `csvkit/cli.py` (read from the 2.2.0 tag, MIT) into `Common/`: `CommonOptions.CreateParser` (`_init_common_parser`, override_flags by list membership), `CommonArguments` (`self.args` with Python's `AttributeError`, `_extract_csv_reader_kwargs` as `CsvReaderArguments`, `_extract_csv_writer_kwargs`, `get_column_offset`, `skip_lines`, `--add-bom`, `additional_input_expected`), `ColumnIdentifiers` (`match_column_identifier`, `parse_column_identifiers`), `ColumnNames` (list or tuple, for the `repr` in error texts), `DefaultHeaders` (`make_default_headers`, agate's `letter_name`), `ColumnSelection` (`get_rows_and_column_names_and_column_ids`), `ColumnNameListing` (`print_column_names`), `CsvkitExceptionHandler` and the two csvkit exceptions.
- Touches widened (no other task in Doing names them): `Snip.Csvkit.Arguments.UnitLibrary.csproj` gains a ProjectReference to `Snip.Csvkit.Agate` for BL-140's dialect, reader and `PythonException`; `Snip.Csvkit.Agate.UnitLibrary.csproj` gains InternalsVisibleTo for Arguments so names print through agate's internal `PythonText`/`PythonFloat` as Python prints them; the Arguments `CLAUDE.md` now describes `Common/`.
- Decisions (ADR-0080): `-u` choices are 0-5 (CPython 3.14 has QUOTE_STRINGS and QUOTE_NOTNULL); `-v` prints only the traceback's last line; exception type names are Python's, qualified as a traceback prints them and unqualified in the handler's line; `-z` overflow at 64-bit C long.
- Upstream quirks kept: the literal `%s` in "Invalid range %s..."; an excluded range open at its end stops before the last column; an unknown `-C` identifier is ignored; a one-name tuple's repr keeps its trailing comma; `str.isdigit` names are read as numbers.
- BL-142's test fixture `Parsing/CsvcutParser.cs` still lists `-u` choices 0-3; csvcut's real parser (built from `CommonOptions` by BL-145) will show `{0,1,2,3,4,5}`.
- `_expand_args` (Windows argument globbing) is filed as BL-180, depending on this task.
- Checked: Measure-CodeQuality for Snip.Csvkit.Arguments.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. dotnet build clean; fast tests 54 projects green (Snip.Csvkit.Arguments.UnitTests 221). All tests are in-memory and platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 5551bbb6 a1b1844a 9f6e8cd9 66449b94 a7d6ebd3.
- 2026-12-17: Doing -> Done. csvkit's common options, override_flags, reader/writer arguments, -K, -n, column identifiers and exception handler work in Snip.Csvkit.Arguments

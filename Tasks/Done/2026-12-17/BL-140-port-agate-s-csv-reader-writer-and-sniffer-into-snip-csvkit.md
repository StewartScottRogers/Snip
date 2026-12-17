---
id: BL-140
title: Port agate's CSV reader, writer and sniffer into Snip.Csvkit.Agate
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-025]
touches: [Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Csv, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/Snip.Csvkit.Agate.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Csv, Original/Csvkit/Snip.Csvkit.Agate.UnitTests/Snip.Csvkit.Agate.UnitTests.csproj, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-140 — Port agate's CSV reader, writer and sniffer into Snip.Csvkit.Agate

## Goal

A new part library Snip.Csvkit.Agate reads and writes CSV exactly as agate 1.14.2's agate.csv over CPython 3.14's csv module does, and sniffs a dialect as csv.Sniffer does.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Start with the new-project skill (Snip.Csvkit.Agate.UnitLibrary and .UnitTests in Original/Csvkit/). Covers agate/csv_py3.py (reader, writer, DictReader, Sniffer wrapper, field_size_limit, line_numbers) and the Python csv dialect parameters csvkit passes (delimiter, quotechar, quoting 0-3, doublequote, escapechar, skipinitialspace, lineterminator). Type inference is BL-141's.

## Acceptance criteria

- [x] Snip.Csvkit.Agate.UnitLibrary and Snip.Csvkit.Agate.UnitTests exist in Original/Csvkit/ and in Snip.slnx, and dotnet build is clean.
- [x] Unit tests pin reading and writing for each quoting style 0-3, doubled and escaped quotes, skipinitialspace, a field over the field size limit (the error text CPython raises) and the writer's line terminator.
- [x] Unit tests pin the sniffer's chosen delimiter and quote character for comma, tab, semicolon and pipe samples, and its error text when it cannot decide.
- [x] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates (Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary).

## Notes

- Sources read (licences recorded first): agate 1.14.2 agate/csv_py3.py and agate/exceptions.py (MIT), CPython v3.14.0 Modules/_csv.c, Lib/csv.py and LICENSE (PSF License Version 2). Decisions in ADR-0079: code points as Python counts them, all six quoting styles (0-5), fields read as string/double/null, field size limit per reader, Python \w as [\p{L}\p{N}_], DictWriter left to a tool task that needs it.
- New library Snip.Csvkit.Agate.UnitLibrary/Csv: CsvDialect (+ CsvDialectOptions, CsvQuoting; dialect_new validation and texts), CsvReader (the parse_process_char state machine), CsvWriter (csv_writerow/join_append_data), CsvSniffer + CsvDelimiterGuesser (Sniffer.sniff), CsvDictReader, AgateCsvReader/AgateCsvWriter/AgateSniffer (agate's wrappers: line numbers, \n terminator, CR to LF, FieldSizeLimitError, sniff warning), PythonTextLines (newline='' line splitting), PythonException/CsvException.
- No Python runs on a lane (ADR-0066), so every expected value is read from the cited source, not measured; each test class names the function it pins.
- 130 unit tests pass; Measure-CodeQuality -Library Snip.Csvkit.Agate.UnitLibrary: 100% line, 100% branch, 0 failing members (worst CRAP 10). Source-generated regexes were replaced by constructed Regex fields because the generator's code counted against the gates.
- Platform: tests use in-memory text only (no file system, paths or processes), so CI on Linux and macOS sees the same results.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f690c6f8 c9c13ac9 8bedd013 e7dce682.
- 2026-12-17: Doing -> Done. Snip.Csvkit.Agate reads, writes and sniffs CSV as agate 1.14.2 over CPython 3.14's csv module

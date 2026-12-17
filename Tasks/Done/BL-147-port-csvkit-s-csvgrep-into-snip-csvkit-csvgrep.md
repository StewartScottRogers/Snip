---
id: BL-147
title: Port csvkit's csvgrep into Snip.Csvkit.Csvgrep
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-147 — Port csvkit's csvgrep into Snip.Csvkit.Csvgrep

## Goal

Snip.Csvkit.Csvgrep runs csvkit 2.2.0's csvgrep (search rows by column values): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvgrep.py at tag 2.2.0, csvkit/grep.py (FilteringCSVReader). -r is a Python re pattern: translate its syntax to .NET where they differ. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [x] Unit tests exercise every csvgrep option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [x] Unit tests pin each argparser.error check in csvgrep.py (text on standard error, exit 2) and -V printing 'csvgrep 2.2.0'.
- [x] Snip.Csvkit.Csvgrep.UnitLibrary meets the coverage and complexity gates.

## Notes

- Source read: csvkit 2.2.0 `csvkit/utilities/csvgrep.py` and `csvkit/grep.py` (MIT), CPython 3.14 `Lib/re/_parser.py` and `argparse.FileType` (PSF), recorded in the library's CLAUDE.md.
- Entry point for BL-156: `CsvgrepTool.Run(arguments, standardInput, standardOutput, standardError)` (and an overload taking `CsvkitToolEnvironment`), returning the exit code.
- Built on the existing csvkit layers: `CommonOptions`, `CommonArguments`, `ColumnSelection`, `ColumnNameListing`, `CsvkitExceptionHandler` (Arguments) and `AgateCsvWriter` (Agate); no change to them.
- `-r` is CPython re: `PythonRegex` checks the pattern as `_parser.py` does (message and position, PatternError, exit 1) and translates it to .NET (ADR-0117). What still differs is filed as BL-258.
- Default taken: `-f` is read as UTF-8, CPython 3.14's encoding on Linux and macOS (Windows would use the ANSI code page); `-f` is opened right after parsing, so an open error is argparse's `argument -f/--file: can't open ...` (exit 2), even with `-n`.
- Measured: 183 unit tests; Measure-CodeQuality for Snip.Csvkit.Csvgrep.UnitLibrary: line 100%, branch 100%, worst CRAP 10, 0 failing members. Solution build clean and fast tests green.
- Platform: tests use in-memory files through the OpenFile seam; the directory case uses a temporary directory it creates and deletes, and pins the path through `repr`, so it holds on every OS. No csvkit binary exists (ADR-0066), so no differential case was added; BL-157 owns those.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: d803ee3f 37c2e25b 7a3e79c0.
- 2026-12-17: Doing -> Done. snip's csvkit port has csvgrep: -c/-m/-r/-f/-i/-a/-n, CPython re patterns and errors, csvkit's error texts and exit codes

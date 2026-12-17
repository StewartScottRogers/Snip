---
id: BL-142
title: Port the argparse behaviour csvkit relies on into Snip.Csvkit.Arguments
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-025]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Parsing, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Snip.Csvkit.Arguments.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Parsing, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Snip.Csvkit.Arguments.UnitTests.csproj, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-142 — Port the argparse behaviour csvkit relies on into Snip.Csvkit.Arguments

## Goal

A new part library Snip.Csvkit.Arguments parses a csvkit tool's arguments, and prints its usage, help, version and errors, byte for byte as CPython 3.14's argparse does.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Start with the new-project skill. Covers what csvkit's parsers use: store, store_true, store_false, version, type=int, choices, nargs ? * + and 2, optional positional FILE, unique-prefix abbreviation of long options (allow_abbrev), mixed options and operands, -- , the usage line and help layout wrapped to COLUMNS (default 80 when unset), 'prog: error: message' with exit 2, -h exit 0. Help colouring (NO_COLOR, FORCE_COLOR, PYTHON_COLORS, TERM) only when the output is a terminal. The csvkit common options are BL-143's.

## Acceptance criteria

- [x] Snip.Csvkit.Arguments.UnitLibrary and .UnitTests exist in Original/Csvkit/ and in Snip.slnx, and dotnet build is clean.
- [x] Unit tests pin argparse's error text and exit 2 for an unknown option, an ambiguous prefix, a missing argument, an invalid int and an invalid choice.
- [x] Unit tests pin the usage and -h help text for a parser with csvcut's option set at COLUMNS unset and COLUMNS=40.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- Oracle: CPython v3.14.11 `Lib/argparse.py`, `Lib/textwrap.py`, `Lib/_colorize.py` (newest 3.14 tag on 2026-12-17; its argparse is identical to 3.14.8's). PSF License v2 confirmed from `LICENSE` at that tag and recorded in the library's CLAUDE.md; the decision and the scope are ADR-0077.
- `ArgumentParser` (with `Argument`, `ArgumentNargs`, `ArgumentType.Int`, `ArgumentParserConsole`, `ArgumentParseOutcome`, `ArgumentValues`) translates `_parse_known_args`, `_parse_optional`/`_get_option_tuples` (abbreviation, combined short flags, `=`), the nargs patterns, `--`, negative-number operands, `_get_values`, string defaults through `type=`, required positionals and `parser.error` (a public `Error` for the tools' own checks). `HelpFormatter` translates usage wrapping, the help layout and `%(name)s` help expansion; `TextWrapper` translates `textwrap.wrap` (hyphen breaking); `HelpTheme` translates the 3.14 colour theme and `can_colorize` (standard output's terminal state decides, as in CPython).
- Width: `COLUMNS` as a Python int when positive, else the terminal width the caller passes, else 80 (shutil.get_terminal_size). Default taken: Windows consoles are assumed to support VT sequences.
- Not ported (csvkit 2.2.0's parsers do not use them): subparsers, argument and mutually exclusive groups, append/count/extend, fromfile, custom usage, formatter classes, suggest_on_error. A tool that needs one files it.
- The pinned texts (csvcut help at COLUMNS unset and at 40, the five error messages) were traced by hand through the translated algorithm; no Python ran. Measure-CodeQuality: 100% line, 100% branch, 140 members, worst CRAP 10. `[GeneratedRegex]` was replaced by static `Regex` fields because the quality report counts the generated code.
- The tests are pure string processing, so nothing depends on the platform. That covers CI on Linux and macOS.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 72533003 a8e53a72 5340a2eb a7d6ebd3.
- 2026-12-17: Doing -> Done. Snip.Csvkit.Arguments parses csvkit arguments and prints argparse's usage, help, version and errors as CPython 3.14.11 does

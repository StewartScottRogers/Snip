---
id: BL-065
title: Port ripgrep's colours, --colors and hyperlinks into Snip.Ripgrep.Printer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-063]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Colours, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Colours]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-065 — Port ripgrep's colours, --colors and hyperlinks into Snip.Ripgrep.Printer

## Goal

Snip.Ripgrep.Printer colours output as rg 16.0.0 does: --color, --colors specs, NO_COLOR and TERM, and --hyperlink-format with --hostname-bin.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: --color=always writes `ESC[0mESC[36m<path>ESC[0m:ESC[0mESC[1mESC[31m<match>ESC[0m`, and NO_COLOR does not turn `always` off. Builds on BL-063's records. ripgrep source: crates/printer/src/color.rs and hyperlink.rs (MIT).

## Acceptance criteria

- [x] Unit tests pin --color=always output and each --colors spec form (type:fg, type:bg, type:style, type:none) against rg 16.0.0 bytes.
- [x] Unit tests cover --color=auto with NO_COLOR and TERM=dumb read through an environment seam.
- [x] Unit tests cover the --hyperlink-format aliases and placeholders, including {wslprefix}.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Built `Snip.Ripgrep.Printer.Colours` (only the Colours folders the touches name): `ColourChoiceResolver` + `TerminalEnvironment` (the environment seam for `--color=auto`), `TerminalColour`, `ColourSpec`, `UserColourSpec` (one `--colors` value), `ColourSpecs` (defaults then values in order), `ColouredOutput` (path/line/column and matched-line bytes), `HyperlinkFormat`/`HyperlinkAliases`/`HyperlinkPath`/`HyperlinkEnvironment`/`HyperlinkOutput`.
- Measured with rg 16.0.0 on Windows: escape order is reset, bold, italic, underline, fg, bg; `intense` turns a named colour into `38;5;(8+n)`; `match:none` leaves lines plain even with a highlight spec; a highlight spec wraps the line and is re-set after each match; every `--colors` and `--hyperlink-format` error message; the 12 aliases (incl. `cursor`, `zed`); `{line}`/`{column}` are 1 when absent; path encoding keeps `A-Za-z0-9/:-._~` and non-ASCII bytes and writes `/C:/...` on Windows; `{wslprefix}` is empty on Windows; `--hostname-bin` output is trimmed, falling back to the system hostname.
- Not measurable here, taken from rg's `--help` and termcolor (MIT): `auto` needs a terminal, `TERM` unset turns colour off except on Windows, any `NO_COLOR` turns it off; non-Windows default path colour magenta; UNC `\?UNC` paths become `//server/share`.
- Decision (sensible default): parsers throw `ColourSpecFormatException`/`HyperlinkFormatException` whose message is rg's text after `error parsing flag --<flag>: `, so the options layer adds the prefix; running the `--hostname-bin` program is left to the caller (`HyperlinkEnvironment.Host` takes its output), keeping the library free of child processes.
- Wiring into StandardPrinter, Options and the command hub lies outside this task's touches: filed as BL-118.
- Quality: Measure-CodeQuality.ps1 -Library Snip.Ripgrep.Printer.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing. Tests are platform-neutral (isWindows passed in; the one Windows-default test has OSCondition).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 23ddfab2 e10d25fe 5148b3d0 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Printer.Colours writes rg 16.0.0's colour bytes, --colors specs, --color=auto rules and --hyperlink-format URLs

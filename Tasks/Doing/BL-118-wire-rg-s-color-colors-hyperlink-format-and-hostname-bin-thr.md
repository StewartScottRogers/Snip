---
id: BL-118
title: Wire rg's --color, --colors, --hyperlink-format and --hostname-bin through snip search's printer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-065]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Standard, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-118 — Wire rg's --color, --colors, --hyperlink-format and --hostname-bin through snip search's printer

## Goal

`snip search --color=always` (and `--colors`, `--hyperlink-format`, `--hostname-bin`) writes the same bytes as rg 16.0.0, using the Colours parts BL-065 built.

## Context

BL-065 built `Snip.Ripgrep.Printer.Colours` (ColourChoiceResolver, UserColourSpec, ColourSpecs, ColouredOutput, HyperlinkFormat, HyperlinkPath, HyperlinkEnvironment, HyperlinkOutput) with rg's bytes and messages pinned by unit tests, but nothing calls them yet. Measured on rg 16.0.0 (Windows):
- `rg --color=always -n --column hello a.txt` writes `ESC[0mESC[32m1ESC[0m:ESC[0m5ESC[0m:say ESC[0mESC[1mESC[31mhelloESC[0m world`: path, line and column go through `ColouredOutput.WriteSpec` (even an empty spec writes `ESC[0m...ESC[0m`), the line content through `ColouredOutput.WriteMatchedLine` before its terminator.
- The hyperlink (`HyperlinkOutput.WriteStart` ... `End`) wraps the path and, without `--heading`, the `:line:column` that follow it; under `--heading` the heading path is wrapped, and each line opens and closes an empty hyperlink before its content. Hyperlinks are written only when colour is on; line and column are 1 when absent (`-l`, `-c`).
- `--colors` and `--hyperlink-format` errors are `rg: error parsing flag --colors: <ColourSpecFormatException.Message>` (and likewise `--hyperlink-format`), exit 2.
- `--hostname-bin` runs the program with no arguments; its trimmed output is the host, otherwise the system's hostname (`HyperlinkEnvironment.Host`). The process run needs a seam and an Integration test.
- `--color=auto` needs stdout's terminal state and the environment (`TerminalEnvironment`).

## Acceptance criteria

- [ ] `snip search --color=always -n --column hello a.txt` and `--colors match:fg:green --colors highlight:bg:yellow` give rg 16.0.0's exact bytes in a differential case.
- [ ] `--hyperlink-format vscode` output (with and without `--heading`) matches rg 16.0.0 in a unit test of the printer.
- [ ] An invalid `--colors` or `--hyperlink-format` value prints rg's message and exits 2.
- [ ] `snip --ai-help` lists the four options.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: b4e95a6a b1611c8d 6f7d716a 40d6db03 db405df1.

---
id: BL-118
title: Wire rg's --color, --colors, --hyperlink-format and --hostname-bin through snip search's printer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-065, BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Standard, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Colours/HyperlinkFormat.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Colours/HyperlinkFormatTests.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md, Tasks/Backlog/BL-483-print-binary-offset-crlf-line-ends-and-no-column-as-rg-does.md]
requirement: none
created: 2026-12-17
completed: 2026-12-22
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

- [x] `snip search --color=always -n --column hello a.txt` and `--colors match:fg:green --colors highlight:bg:yellow` give rg 16.0.0's exact bytes in a differential case.
- [x] `--hyperlink-format vscode` output (with and without `--heading`) matches rg 16.0.0 in a unit test of the printer.
- [x] An invalid `--colors` or `--hyperlink-format` value prints rg's message and exits 2.
- [x] `snip --ai-help` lists the four options.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- 2026-12-18 (sub-agent run): built everything this task can reach without `snip search` itself, which is still `NotYetPorted` until BL-066 wires `RipgrepCommand`. Measured every byte on rg 16.0.0 (Windows) and read ripgrep 16.0.0's `crates/printer/src/standard.rs`, `summary.rs`, `hyperlink/mod.rs` and `crates/core/flags/hiargs.rs` (MIT, ADR-0003).
- Printer (`Standard`): `StandardPrinterOptions.Colours` (null = colour off) and `.Hyperlinks` (`PrinterHyperlinks`); `PrinterOutput` (was `CountingOutput`) writes colour and OSC 8 escapes only when colour is on and never counts them in `--stats`' bytes printed; `PreludeWriter` ports rg's `PreludeWriter` (hyperlink around the fields, the last separator after it, line-dependent formats relinked under `--heading`); `LineContentWriter` ports `write_line`, `write_colored_line`, `write_colored_matches` and `write_exceeded_line`; `StandardLineWriter` follows rg's `needs_match_granularity` (colour, `--column`, `-r`, `--vimgrep`, `-o`, `--stats`), which also fixes `-M` without colour: `[Omitted long line with N matches]` and `[... N more matches]` under `--column`. `HyperlinkTarget.Resolve` is rg's `{path}` source (absolute on Windows, canonicalized elsewhere).
- Options: `--colors` and `--hyperlink-format` are checked while parsing (`rg: error parsing flag --colors: ...`, exit 2 in `RipgrepParseResult`), in rg's order with other flag errors. Options now references Printer for the parsers.
- Outside the original `touches` (no task in Doing touched them): `HyperlinkFormat` lacked rg's `{column}` without `{line}` error; added with a test.
- Snip.Ripgrep: `RipgrepPrinterColours.Resolve` (`--color` through `ColourChoiceResolver`, `--colors` over the defaults, the hyperlink format, `{host}`, `{wslprefix}`) and `RipgrepHostname` (`--hostname-bin` resolved by `ExecutableResolver` and run with no arguments through `IChildProcessStarter`; a failure, a non-zero exit, non-UTF-8 or blank output falls back to `Dns.GetHostName`). The real process run is `SystemChildProcessStarter`, whose Integration tests BL-090 added; no new real-process code, so no new Integration test. As rg does, the hostname is found (the program run) whatever the format.
- For BL-066: build the printer's options with `RipgrepPrinterColours.Resolve(settings, new TerminalEnvironment(stdoutIsTerminal, Environment.GetEnvironmentVariable, OperatingSystem.IsWindows()), RipgrepHostname.ForCurrentProcess(), path => HyperlinkTarget.Resolve(path, OperatingSystem.IsWindows()))` and set `Colours` and `Hyperlinks` from it; describe the four options in `--ai-help`.
- Not ported here: `--crlf`'s terminator trimming in coloured lines and the hyperlinked path in binary-file messages (the printer has neither yet).
- 2026-12-22 (sub-agent run): wired through `RipgrepRun`; the options are no longer refused. `touches` widened to the differential tests, KnownDifferences.txt, ADR-0176 and BL-483 (no other task in Doing names them). RipgrepColourDifferentialTests compares 58 command lines with rg 16.0.0, and 149 more were compared by hand without a difference. Coloured lines under `--crlf` end with LF where rg writes CR LF: added to BL-483.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: b4e95a6a b1611c8d 6f7d716a 40d6db03 db405df1.
- 2026-12-18: Printer, Options and Snip.Ripgrep parts done and gated (100% line and branch, complexity <= 10). Criteria 1, 3 and 4 need `snip search` to run, which BL-066 wires; blocked on BL-066.
- 2026-12-18: Doing -> Blocked. Criteria 1, 3 and 4 need snip search itself to run (differential case, printed error, --ai-help), which BL-066 wires; BL-066 waits on BL-035, BL-036 and BL-041. Clears when BL-066 is Done (Claude).
- 2026-12-18: Blocked -> Backlog. Waits on BL-066 (wiring snip search), now in its depends-on; the printer work is pushed
- 2026-12-22: Backlog -> Doing. Criteria at claim: b4e95a6a b1611c8d 6f7d716a 40d6db03 db405df1.
- 2026-12-22: Doing -> Backlog. needs Snip.Ripgrep.UnitLibrary/RipgrepRun.cs, which BL-492 changes first; claim after BL-492 is done
- 2026-12-22: Backlog -> Doing. Criteria at claim: b4e95a6a b1611c8d 6f7d716a 40d6db03 db405df1.
- 2026-12-22: Doing -> Done. snip search colours and hyperlinks its output as rg 16.0.0 does: --color, --colors, --pretty, --hyperlink-format and --hostname-bin

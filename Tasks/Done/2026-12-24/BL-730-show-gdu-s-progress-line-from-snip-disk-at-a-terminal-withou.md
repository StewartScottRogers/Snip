---
id: BL-730
title: Show gdu's progress line from snip disk at a terminal without -p
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-308]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests/ScanTallyTests.cs, Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json, Original/Gdu/Snip.Gdu.Report.UnitTests/Json/JsonAnalysisFileTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduTerminalDifferentialTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/UntimedProgressRunner.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientDiskProgressTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolCatalogueDiskProgressTests.cs, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-730 — Show gdu's progress line from snip disk at a terminal without -p

## Goal

At a terminal without `-p`, `snip disk` shows gdu's progress line while it scans or imports, and blanks it before the listing, as gdu 6.0.0 does.

## Context

Found by BL-308 (ADR-0294). gdu's `internal/stdout/stdout.go` (MIT) shows progress when standard output is a terminal and `-p` is not given, for listings (`-n`, `-s`, `-t`, `--depth`), also with `-c`. Measured on a pseudo-terminal: even a scan too short for a progress line writes `\r`, 100 spaces and `\r` before the listing (`clearProgress`); `-f` writes `\r` + 40 spaces + `\r ⠇ Reading analysis from file...` and then `\r` + 40 spaces + `\r`. `-d` writes none. `-u` changes the spinner's characters. Measure `-o` and `-r`. snip writes nothing of this today.

## Acceptance criteria

- [x] A unit test pins the bytes `snip disk -n t` writes to a terminal for a scan too short for a progress line, and that `-np` and a pipe get none of them.
- [x] A unit test with an injected clock pins one progress line of a longer scan, coloured and with `-c`, as measured from gdu.
- [x] A unit test pins what `-n -f` writes to a terminal.
- [x] `GduTerminalDifferentialTests` compares `-n t` on a pseudo-terminal, and `snip --ai-help` no longer says that the progress line is not shown.

## Notes

- `touches` widened: the scanner counts for the line (`ScanTally`), a file that `-f` cannot open is told apart (`JsonImportOutcome.IsOpened`), and tests
  show that the .NET API and the MCP server get no line. No other task in Doing named these files.
- Measured on a Linux pseudo-terminal and read in gdu's source (ADR-0414). `-o` also shows a line for its scan and one for writing the file, blanked by an
  escape; `-d` and a listing from `-r` show none. gdu writes its line into the export with `-o -`; snip does not.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 75a021f0 977fbc4a 8277cd4d 21ed2be9.
- 2026-12-24: Doing -> Done. snip disk shows gdu's progress line at a terminal without -p, and blanks it before the listing or an error

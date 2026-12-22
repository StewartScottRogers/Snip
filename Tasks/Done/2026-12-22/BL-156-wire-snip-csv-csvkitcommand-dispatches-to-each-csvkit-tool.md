---
id: BL-156
title: Wire snip csv: CsvkitCommand dispatches to each csvkit tool
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-144, BL-145, BL-146, BL-147, BL-148, BL-149, BL-150, BL-151, BL-152, BL-153, BL-155]
touches: [Original/Csvkit/Snip.Csvkit.UnitLibrary, Original/Csvkit/Snip.Csvkit.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-156 — Wire snip csv: CsvkitCommand dispatches to each csvkit tool

## Goal

snip csv <tool> [arguments] runs each ported csvkit tool through Console, Api and Mcp, and snip --ai-help documents every tool.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Per ADR-0067: the first operand names the tool (csvcut, not cut); no tool or an unknown name prints a usage line naming the tools to standard error and exits 2; csvsql, sql2csv and csvpy answer through NotYetPorted.Report until they are ported. Registration is one line per tool. Add a CsvkitAiHelp section like Snip.Duff.UnitLibrary's DuffAiHelp.

## Acceptance criteria

- [x] Unit tests run snip csv with each of the eleven ported tool names and see that tool's output.
- [x] Unit tests pin snip csv with no tool and with an unknown tool: the usage line on standard error and exit 2.
- [x] Unit tests pin csvsql, sql2csv and csvpy answering through NotYetPorted.Report (exit 2).
- [x] snip --ai-help lists every csvkit tool and its options.
- [x] Snip.Csvkit.UnitLibrary meets the coverage and complexity gates.

## Notes

- 2026-12-18: Delivered by a Claude sub-agent. `CsvkitTools.ByName` registers the fourteen csvkit names one line each (eleven parts; csvsql, sql2csv and csvpy `null`, answering `snip csv <tool>: not yet ported from csvkit.` through NotYetPorted.Report until BL-335). `CsvkitProcessEnvironment` gives a real run the process environment, the real disk and terminal flags only for the console's own streams; `CsvkitAiHelp` documents every tool. IsPorted is true. No tool or an unknown name: an argparse-style usage line naming the tools and an error line, exit 2 (ADR-0067; wording decided here after CPython 3.14 subparsers). Verified end to end with the built snip.exe on csvkit's examples/dummy.csv and dummy3.csv: csvlook dummy3.csv, csvjson dummy.csv, csvcut -c 1,3 and the others match csvkit 2.2.0's tests (no binary exists, so nothing was measured). 38 unit tests; Measure-CodeQuality -Library Snip.Csvkit.UnitLibrary: 100% line, 100% branch, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8bd6bbf2 e1f982f7 bafe1f27 169c7061 0253f8fd.
- 2026-12-18: Doing -> Done. snip csv <tool> runs csvclean, csvcut, csvformat, csvgrep, csvjoin, csvjson, csvlook, csvsort, csvstack, csvstat and in2csv through every host; csvsql, sql2csv and csvpy answer not yet ported

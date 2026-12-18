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
completed:
---
# BL-156 — Wire snip csv: CsvkitCommand dispatches to each csvkit tool

## Goal

snip csv <tool> [arguments] runs each ported csvkit tool through Console, Api and Mcp, and snip --ai-help documents every tool.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Per ADR-0067: the first operand names the tool (csvcut, not cut); no tool or an unknown name prints a usage line naming the tools to standard error and exits 2; csvsql, sql2csv and csvpy answer through NotYetPorted.Report until they are ported. Registration is one line per tool. Add a CsvkitAiHelp section like Snip.Duff.UnitLibrary's DuffAiHelp.

## Acceptance criteria

- [ ] Unit tests run snip csv with each of the eleven ported tool names and see that tool's output.
- [ ] Unit tests pin snip csv with no tool and with an unknown tool: the usage line on standard error and exit 2.
- [ ] Unit tests pin csvsql, sql2csv and csvpy answering through NotYetPorted.Report (exit 2).
- [ ] snip --ai-help lists every csvkit tool and its options.
- [ ] Snip.Csvkit.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8bd6bbf2 e1f982f7 bafe1f27 169c7061 0253f8fd.

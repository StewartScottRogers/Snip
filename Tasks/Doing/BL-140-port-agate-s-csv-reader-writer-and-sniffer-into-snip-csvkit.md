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
completed:
---
# BL-140 — Port agate's CSV reader, writer and sniffer into Snip.Csvkit.Agate

## Goal

A new part library Snip.Csvkit.Agate reads and writes CSV exactly as agate 1.14.2's agate.csv over CPython 3.14's csv module does, and sniffs a dialect as csv.Sniffer does.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Start with the new-project skill (Snip.Csvkit.Agate.UnitLibrary and .UnitTests in Original/Csvkit/). Covers agate/csv_py3.py (reader, writer, DictReader, Sniffer wrapper, field_size_limit, line_numbers) and the Python csv dialect parameters csvkit passes (delimiter, quotechar, quoting 0-3, doublequote, escapechar, skipinitialspace, lineterminator). Type inference is BL-141's.

## Acceptance criteria

- [ ] Snip.Csvkit.Agate.UnitLibrary and Snip.Csvkit.Agate.UnitTests exist in Original/Csvkit/ and in Snip.slnx, and dotnet build is clean.
- [ ] Unit tests pin reading and writing for each quoting style 0-3, doubled and escaped quotes, skipinitialspace, a field over the field size limit (the error text CPython raises) and the writer's line terminator.
- [ ] Unit tests pin the sniffer's chosen delimiter and quote character for comma, tab, semicolon and pipe samples, and its error text when it cannot decide.
- [ ] Snip.Csvkit.Agate.UnitLibrary meets the coverage and complexity gates (Measure-CodeQuality.ps1 -Library Snip.Csvkit.Agate.UnitLibrary).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f690c6f8 c9c13ac9 8bedd013 e7dce682.

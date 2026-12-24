---
id: BL-610
title: Run in2csv's xls, xlsx and dbf formats beside the real csvkit in In2csvDifferentialTests
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-304]
touches: [Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests/In2csvDifferentialTests.cs, Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests/In2csvBinaryFiles.cs, Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests/CsvkitToolComparer.cs, Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests/Snip.Conformance.Csvkit.IntegrationTests.csproj, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Excel/XlsxFixture.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-610 — Run in2csv's xls, xlsx and dbf formats beside the real csvkit in In2csvDifferentialTests

## Goal

In2csvDifferentialTests compares xls, xlsx and dbf conversion with the real csvkit 2.2.0, so that a regression shows in the container run.

## Context

BL-304 compared its hand-built xls files with the real in2csv by a throwaway script; xlsx and dbf were pinned from source only (ADR-0145). `XlsFixture`, `XlsxFixture` and `DbfFixture` in Snip.Csvkit.In2csv.UnitTests build the files; linking them into the conformance project may need its project file in `touches`. The real tool prints the full path of agate's `utils.py` in warnings, so choose files without unnamed columns.

## Acceptance criteria

- [x] xls, xlsx and dbf files, with -n, --sheet and --write-sheets for the first two, give the same exit code, output and written files as the real in2csv in the container of ADR-0195.
- [x] Without csvkit the tests end Inconclusive, as the others there do.

## Notes

- `touches` widened: the project file links the three fixture builders, `In2csvBinaryFiles` holds the new workbooks and tables, and `CsvkitToolComparer` now compares the files a tool writes and takes bytes as standard input.
- `XlsxFixture` was a damaged workbook that the real in2csv refuses, so every xlsx case failed at first. It is now valid; that snip converts the damaged forms is BL-753 and a line in `KnownDifferences.txt`. No other difference was found.
- A sheet name such as `there/../../escaped` leaves the workbook's folder in both tools where `book_there` exists, as ADR-0305 decided. The cases keep the workbook one folder down, so such a file stays in the fixture.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: cd7f14c1 61400681.
- 2026-12-23: Doing -> Done. 72 in2csv cases, xls, xlsx and dbf among them, match csvkit 2.2.0 in the container; Inconclusive without it.

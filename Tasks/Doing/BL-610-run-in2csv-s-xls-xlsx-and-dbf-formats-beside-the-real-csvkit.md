---
id: BL-610
title: Run in2csv's xls, xlsx and dbf formats beside the real csvkit in In2csvDifferentialTests
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-304]
touches: [Conformance/Csvkit/Snip.Conformance.Csvkit.IntegrationTests/In2csvDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-610 — Run in2csv's xls, xlsx and dbf formats beside the real csvkit in In2csvDifferentialTests

## Goal

In2csvDifferentialTests compares xls, xlsx and dbf conversion with the real csvkit 2.2.0, so that a regression shows in the container run.

## Context

BL-304 compared its hand-built xls files with the real in2csv by a throwaway script; xlsx and dbf were pinned from source only (ADR-0145). `XlsFixture`, `XlsxFixture` and `DbfFixture` in Snip.Csvkit.In2csv.UnitTests build the files; linking them into the conformance project may need its project file in `touches`. The real tool prints the full path of agate's `utils.py` in warnings, so choose files without unnamed columns.

## Acceptance criteria

- [ ] xls, xlsx and dbf files, with -n, --sheet and --write-sheets for the first two, give the same exit code, output and written files as the real in2csv in the container of ADR-0195.
- [ ] Without csvkit the tests end Inconclusive, as the others there do.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: cd7f14c1 61400681.

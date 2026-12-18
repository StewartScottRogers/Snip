---
id: BL-152
title: Port csvkit's csvsort into Snip.Csvkit.Csvsort
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-209, BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvsort.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvsort.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-152 — Port csvkit's csvsort into Snip.Csvkit.Csvsort

## Goal

Snip.Csvkit.Csvsort runs csvkit 2.2.0's csvsort (sort rows by columns): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvsort.py at tag 2.2.0 and agate's Table.order_by (stable sort, nulls last). Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [ ] Unit tests exercise every csvsort option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [ ] Unit tests pin each argparser.error check in csvsort.py (text on standard error, exit 2) and -V printing 'csvsort 2.2.0'.
- [ ] Snip.Csvkit.Csvsort.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: dccc51a7 9cc7010c fddb0ccb.

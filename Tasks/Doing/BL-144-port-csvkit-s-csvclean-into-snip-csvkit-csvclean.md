---
id: BL-144
title: Port csvkit's csvclean into Snip.Csvkit.Csvclean
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvclean.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvclean.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-144 — Port csvkit's csvclean into Snip.Csvkit.Csvclean

## Goal

Snip.Csvkit.Csvclean runs csvkit 2.2.0's csvclean (report and fix common errors): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvclean.py at tag 2.2.0, csvkit/cleanup.py (RowChecker). Pin the error CSV on standard error with and without --label and exit 1 when errors are found. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [ ] Unit tests exercise every csvclean option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [ ] Unit tests pin each argparser.error check in csvclean.py (text on standard error, exit 2) and -V printing 'csvclean 2.2.0'.
- [ ] Snip.Csvkit.Csvclean.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9e3160c6 40ed4bc1 44f28751.

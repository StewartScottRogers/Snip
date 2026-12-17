---
id: BL-146
title: Port csvkit's csvformat into Snip.Csvkit.Csvformat
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvformat.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvformat.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-146 — Port csvkit's csvformat into Snip.Csvkit.Csvformat

## Goal

Snip.Csvkit.Csvformat runs csvkit 2.2.0's csvformat (convert to a custom output format): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvformat.py at tag 2.2.0. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [ ] Unit tests exercise every csvformat option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [ ] Unit tests pin each argparser.error check in csvformat.py (text on standard error, exit 2) and -V printing 'csvformat 2.2.0'.
- [ ] Snip.Csvkit.Csvformat.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 34ea5aed a4105e03 79134767.

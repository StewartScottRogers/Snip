---
id: BL-148
title: Port csvkit's csvstack into Snip.Csvkit.Csvstack
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvstack.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvstack.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-148 — Port csvkit's csvstack into Snip.Csvkit.Csvstack

## Goal

Snip.Csvkit.Csvstack runs csvkit 2.2.0's csvstack (stack rows from several files): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvstack.py at tag 2.2.0. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [ ] Unit tests exercise every csvstack option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [ ] Unit tests pin each argparser.error check in csvstack.py (text on standard error, exit 2) and -V printing 'csvstack 2.2.0'.
- [ ] Snip.Csvkit.Csvstack.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8f1e0d02 9dca71a3 f031e221.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 8f1e0d02 9dca71a3 f031e221.

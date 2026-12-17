---
id: BL-147
title: Port csvkit's csvgrep into Snip.Csvkit.Csvgrep
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-147 — Port csvkit's csvgrep into Snip.Csvkit.Csvgrep

## Goal

Snip.Csvkit.Csvgrep runs csvkit 2.2.0's csvgrep (search rows by column values): every option in Documentation/Product/Upstreams/Csvkit.md for it, its output bytes, its error messages and exit codes.

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/csvgrep.py at tag 2.2.0, csvkit/grep.py (FilteringCSVReader). -r is a Python re pattern: translate its syntax to .NET where they differ. Expose one entry point taking the arguments after the tool name, standard input, standard output and standard error, and returning the exit code, so BL-156 can register it with one line.

## Acceptance criteria

- [ ] Unit tests exercise every csvgrep option listed in Documentation/Product/Upstreams/Csvkit.md and pin its output on a small fixture.
- [ ] Unit tests pin each argparser.error check in csvgrep.py (text on standard error, exit 2) and -V printing 'csvgrep 2.2.0'.
- [ ] Snip.Csvkit.Csvgrep.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: d803ee3f 37c2e25b 7a3e79c0.

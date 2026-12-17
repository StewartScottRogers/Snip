---
id: BL-061
title: Port ripgrep's line search, context, binary detection and encodings into Snip.Ripgrep.Searcher
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-060]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Search, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Search]
requirement: none
created: 2026-12-17
completed:
---
# BL-061 — Port ripgrep's line search, context, binary detection and encodings into Snip.Ripgrep.Searcher

## Goal

Snip.Ripgrep.Searcher searches a byte stream line by line with the Matcher: context lines (-A, -B, -C, --passthru), -m, --stop-on-nonmatch, binary detection (implicit skip, --binary, -a), -E encodings with BOM sniffing, and --max-bytes.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: a NUL byte makes a file binary; --binary reports `binary file matches (found "\0" byte around offset 3)`; -a searches it as text. ripgrep source: crates/searcher (MIT). Emit match and context records; the adapter to the Printer's own records is BL-066's.

## Acceptance criteria

- [ ] Unit tests cover each behaviour named in the goal against output measured with rg 16.0.0, including the binary offset for a NUL at offset 3.
- [ ] UTF-16LE and UTF-16BE files with a BOM are searched as text, and -E with an unknown encoding gives rg 16.0.0's error text, in unit tests.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9081bf2e 6caf427c 5970ef41.

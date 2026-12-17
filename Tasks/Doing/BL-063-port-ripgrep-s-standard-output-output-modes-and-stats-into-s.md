---
id: BL-063
title: Port ripgrep's standard output, output modes and --stats into Snip.Ripgrep.Printer
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Standard]
requirement: none
created: 2026-12-17
completed:
---
# BL-063 — Port ripgrep's standard output, output modes and --stats into Snip.Ripgrep.Printer

## Goal

Snip.Ripgrep.Printer writes ripgrep's standard output and output modes byte for byte: path:line, --heading, -n and -N, --column, -b, -o, -r, -M and --max-columns-preview, --trim, the separators, -0, --vimgrep, --path-separator, -c, --count-matches, -l, --files-without-match, --include-zero, -H and -I, and --stats.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: `src\main.rs:2:15:` for --vimgrep, context lines joined with `-`, the --stats block. Define the Printer's own input records (path, line bytes, match spans, context flag) so it does not wait on the Searcher. ripgrep source: crates/printer standard.rs and summary.rs (MIT).

## Acceptance criteria

- [ ] Unit tests pin each option named in the goal against output measured with rg 16.0.0, with paths kept platform-neutral.
- [ ] --stats prints the lines measured in Documentation/Product/Upstreams/Ripgrep.md, with the timing lines from an injected TimeProvider.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 830f275a 981448fa 5970ef41.

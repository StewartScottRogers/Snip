---
id: BL-065
title: Port ripgrep's colours, --colors and hyperlinks into Snip.Ripgrep.Printer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-063]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Colours, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Colours]
requirement: none
created: 2026-12-17
completed:
---
# BL-065 — Port ripgrep's colours, --colors and hyperlinks into Snip.Ripgrep.Printer

## Goal

Snip.Ripgrep.Printer colours output as rg 16.0.0 does: --color, --colors specs, NO_COLOR and TERM, and --hyperlink-format with --hostname-bin.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: --color=always writes `ESC[0mESC[36m<path>ESC[0m:ESC[0mESC[1mESC[31m<match>ESC[0m`, and NO_COLOR does not turn `always` off. Builds on BL-063's records. ripgrep source: crates/printer/src/color.rs and hyperlink.rs (MIT).

## Acceptance criteria

- [ ] Unit tests pin --color=always output and each --colors spec form (type:fg, type:bg, type:style, type:none) against rg 16.0.0 bytes.
- [ ] Unit tests cover --color=auto with NO_COLOR and TERM=dumb read through an environment seam.
- [ ] Unit tests cover the --hyperlink-format aliases and placeholders, including {wslprefix}.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 23ddfab2 e10d25fe 5148b3d0 5970ef41.

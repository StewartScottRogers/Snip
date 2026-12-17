---
id: BL-064
title: Port ripgrep's --json output into Snip.Ripgrep.Printer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-063]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Json, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Json]
requirement: none
created: 2026-12-17
completed:
---
# BL-064 — Port ripgrep's --json output into Snip.Ripgrep.Printer

## Goal

Snip.Ripgrep.Printer writes ripgrep's --json output: begin, match, context, end and summary messages, as rg 16.0.0 does.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md (`rg --json hello src`). Builds on BL-063's input records. Use System.Text.Json's writer; match rg's key order and number formatting, and its `bytes` form for text that is not UTF-8. ripgrep source: crates/printer/src/json.rs (MIT).

## Acceptance criteria

- [ ] Unit tests pin each message type against rg 16.0.0 output, with elapsed times from an injected TimeProvider.
- [ ] A path or line that is not valid UTF-8 is written in rg's base64 `bytes` form, in a unit test.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ee372bdf 77d223f4 5970ef41.

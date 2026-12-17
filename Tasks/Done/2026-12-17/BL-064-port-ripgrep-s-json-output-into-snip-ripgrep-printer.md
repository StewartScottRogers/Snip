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
completed: 2026-12-17
---
# BL-064 — Port ripgrep's --json output into Snip.Ripgrep.Printer

## Goal

Snip.Ripgrep.Printer writes ripgrep's --json output: begin, match, context, end and summary messages, as rg 16.0.0 does.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md (`rg --json hello src`). Builds on BL-063's input records. Use System.Text.Json's writer; match rg's key order and number formatting, and its `bytes` form for text that is not UTF-8. ripgrep source: crates/printer/src/json.rs (MIT).

## Acceptance criteria

- [x] Unit tests pin each message type against rg 16.0.0 output, with elapsed times from an injected TimeProvider.
- [x] A path or line that is not valid UTF-8 is written in rg's base64 `bytes` form, in a unit test.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Measured rg 16.0.0 (`rg --json -C1 alpha a.txt`, `rg --json alpha b.txt` with a 0xFF byte, `rg --json zzz a.txt`, `rg --json alpha a.txt b.txt`, `rg --json -r X alpha a.txt`) and pinned each in `Json/JsonPrinterTests.cs`, with rg's elapsed times from a stepping TimeProvider.
- Decision (ADR-0035): messages are written by hand with serde_json's escaping instead of `Utf8JsonWriter`, whose encoders escape characters serde_json writes raw; the summary's keys are sorted as rg's `serde_json::Value` sorts them. `bytes_printed` in `end` excludes the end message itself (measured 229 = begin + match).
- Paths reach the printer as .NET strings, so they are always written as text (rg on Windows does the same); the base64 `bytes` form is pinned for a line. `binary_offset` is always null until binary detection reaches the printer.
- Quality: Measure-CodeQuality.ps1 -Library Snip.Ripgrep.Printer.UnitLibrary gives 100% line and branch, 0 failing members, worst CRAP 10 (an escape table replaced a 15-branch switch).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ee372bdf 77d223f4 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Printer writes rg 16.0.0's --json begin, match, context, end and summary messages byte for byte

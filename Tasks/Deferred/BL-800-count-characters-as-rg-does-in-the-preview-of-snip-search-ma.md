---
id: BL-800
title: Count characters as rg does in the preview of snip search --max-columns-preview
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-483]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary/Standard/LineContentWriter.cs, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests/Standard/StandardPrinterLineTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-800 — Count characters as rg does in the preview of snip search --max-columns-preview

## Goal

`snip search -M <n> --max-columns-preview` cuts a long line after the same characters as rg 16.0.0, which counts grapheme clusters.

## Context

Found in BL-483 on rg 16.0.0 (Windows). `LineContentWriter.PreviewLength` counts Unicode scalar values, rg counts grapheme clusters:
- `-M3 --max-columns-preview hello` on four letters e each followed by U+0301, then ` hello`: rg prints three accented letters, snip one
  and a half.
- `-M2 --max-columns-preview hello` on a family emoji (U+1F468 U+200D U+1F469 U+200D U+1F467), then `ab hello`: rg prints the emoji and
  `a`, snip U+1F468 U+200D.

`System.Globalization.StringInfo` finds grapheme clusters; bytes that are not UTF-8 have to be measured too.

## Acceptance criteria

- [ ] Both command lines give rg 16.0.0's bytes in a unit test.
- [ ] A line with a byte that is not UTF-8 before the cut gives rg 16.0.0's bytes in a unit test.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.

---
id: BL-483
title: Print binary_offset, CRLF line ends and --no-column as rg does in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-483 — Print binary_offset, CRLF line ends and --no-column as rg does in snip search

## Goal

The printer closes these differences from rg 16.0.0 found by comparing `snip search` with it.

## Context

Measured on rg 16.0.0 (Windows) in BL-066:
- `--json` on a file with a NUL byte: the end message has `"binary_offset":3`; Snip.Ripgrep.Printer.Json always writes null. `SearchedFile.Binary` in Snip.Ripgrep knows the offset.
- `--crlf -o hello` ends each printed match with CR LF; snip writes LF.
- `--crlf --color=always hello` also ends each coloured line with CR LF, whatever the file has, outside the `highlight` colour; snip writes LF (found in BL-118; a case is in RipgrepKnownDifferenceTests).
- `--vimgrep --no-column g f.txt` prints `f.txt:7:g`; snip prints `f.txt:7:1:g`.

## Acceptance criteria

- [ ] Each command line in Context gives rg 16.0.0's bytes in a unit test.
- [ ] `RipgrepAiHelp` no longer says that `binary_offset` is always null.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 85a9e183 64358385 db405df1.

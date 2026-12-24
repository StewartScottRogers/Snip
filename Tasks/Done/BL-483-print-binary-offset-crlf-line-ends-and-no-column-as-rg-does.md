---
id: BL-483
title: Print binary_offset, CRLF line ends and --no-column as rg does in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Printer.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepKnownDifferenceTests.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepOptionDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0035-ripgrep-json-printer-writes-serde-json-bytes-by-hand.md, Documentation/Planning/Decisions/ADR-0176-snip-search-applies-ripgrep-s-file-rules-itself-prints-each-file-whole-and-refuses-what-is-not-ported.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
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

- [x] Each command line in Context gives rg 16.0.0's bytes in a unit test.
- [x] `RipgrepAiHelp` no longer says that `binary_offset` is always null.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- Compared 1,199 command lines with rg 16.0.0 (Windows), carriage returns kept. rg ends with CR LF every line it ends itself under `--crlf`:
  `-o`, colour, a last line without an end, `-M` messages, headings, counts, `-l` paths, and on one thread the separators between files.
  A line printed whole keeps its own end. The binary file message, `--stats`, `--files` and, on several threads, the separators between
  files keep LF.
- Also fixed, found on the way: `--vimgrep -N` still printed the line number; `--crlf -o` found an empty match before the carriage return
  (`.*`, `^`); `--null-data --files` ended paths with a NUL.
- `touches` widened: the two Ripgrep differential test classes, because the four cases listed as known differences now pass and move to
  the ordinary ones; ADR-0035 and ADR-0176, which said `binary_offset` is always null.
- What still differs in those command lines is the bytes searched in files with a NUL byte, which BL-484 closes.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 85a9e183 64358385 db405df1.
- 2026-12-23: Doing -> Done. snip search prints binary_offset, ends lines with CR LF under --crlf, and leaves out the column or line number under --vimgrep as rg 16.0.0 does.

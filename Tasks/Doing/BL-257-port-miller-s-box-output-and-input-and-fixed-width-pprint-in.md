---
id: BL-257
title: Port Miller's box output and input and fixed-width PPRINT input into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-185]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Box, Original/Miller/Snip.Miller.Formats.UnitTests/Box, Original/Miller/Snip.Miller.Formats.UnitLibrary/FixedWidth, Original/Miller/Snip.Miller.Formats.UnitTests/FixedWidth]
requirement: none
created: 2026-12-17
completed:
---
# BL-257 — Port Miller's box output and input and fixed-width PPRINT input into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes Miller's box format (`--ibox`, `--obox`, `--box`) and reads fixed-width PPRINT (`--fixed`, `--fw`) byte for byte as mlr 6.24.0 does.

## Context

Left out of BL-185 for size (ADR-0114). Upstream: `pkg/output/record_writer_pprint.go` (`writeHeterogenousListBoxed`, `escapeBoxValue`), `pkg/input/record_reader_pprint.go` (`RecordReaderPprintFixedSplit`, `NewFixedWidthSplitter`) and the box reader, at tag v6.24.0 (BSD-2-Clause, BL-027). Reuse BL-185's internal `TableRowReader`, `TableRowFormat`, `TableRowSplitter`, `PprintBorder` and `TerminalWidth` in `Pprint/` without changing them where possible; new code goes in the `Box/` and `FixedWidth/` folders. Measure every expected output with the pinned mlr binary (Get-UpstreamBinaries.ps1).

## Acceptance criteria

- [ ] Box output and box input each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary, including a value holding the box's bar character.
- [ ] `--fixed` with each spec form (`widths:...`, left-align, left-align-multi-word, right-align, right-align-multi-word) and `--fw` each have a unit test with mlr 6.24.0's measured output, and `--fixed` with `--barred-input` gives upstream's error.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes


## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 1ee7abdc 477acac3 960668a0.

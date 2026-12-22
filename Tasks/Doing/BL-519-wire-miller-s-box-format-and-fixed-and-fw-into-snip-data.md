---
id: BL-519
title: Wire Miller's box format and --fixed and --fw into snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-257]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordReaders.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerOptionsCopy.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftFileFormat.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftRecords.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordReadersTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-519 — Wire Miller's box format and --fixed and --fw into snip data

## Goal

`snip data` reads and writes box (`--ibox`, `--obox`, `--box` and the `u` keystroke-savers) and reads fixed-width PPRINT (`--fixed`, `--fw`) as mlr 6.24.0 does.

## Context

BL-257 built `BoxRecordReader`, `BoxRecordWriter`, `FixedWidthRecordReader` and `FixedWidthColumns` in Snip.Miller.Formats (ADR-0189), but nothing makes them yet: both format catalogues list `box` as not yet ported, so snip answers exit 2, and `--fixed` and `--fw` are parsed into `MillerReaderOptions.FixedWidthSpec`, which nothing reads, so snip silently reads the input as plain PPRINT. In `RecordReaderCatalogue`, `pprint` makes a `FixedWidthRecordReader` when a specification is given (null and empty both mean none, as in mlr), passing `--barred-input` so it gives upstream's error; other input formats ignore the specification. mlr keeps the columns from one input file to the next, so one `FixedWidthColumns` goes to the readers of all of a run's inputs, as `JsonListInput` does. `MillerOptionsCopy` does not copy `FixedWidthSpec`: measure whether mlr's `join -i pprint` honours it. Name the flags in `MillerAiHelp`.

## Acceptance criteria

- [ ] `snip data --icsv --obox cat`, `--ibox --ojson cat` and `--box cat` give mlr 6.24.0's measured output in a unit test of the command.
- [ ] `--ipprint --fw`, `--ipprint --fixed widths:...` over two files with no empty line between them, and `--fw --barred-input` give mlr 6.24.0's measured output, error text and exit code in unit tests.
- [ ] `box` is in `PortedFormatNames` of both catalogues, and `MillerAiHelp` names the box and fixed-width flags.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.Formats.UnitLibrary and Snip.Miller.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: 424660f0 57bd2eda b551f8d8 e80d84d4.

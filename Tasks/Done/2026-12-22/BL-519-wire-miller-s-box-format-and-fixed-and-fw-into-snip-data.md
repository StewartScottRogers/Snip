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
completed: 2026-12-22
---
# BL-519 — Wire Miller's box format and --fixed and --fw into snip data

## Goal

`snip data` reads and writes box (`--ibox`, `--obox`, `--box` and the `u` keystroke-savers) and reads fixed-width PPRINT (`--fixed`, `--fw`) as mlr 6.24.0 does.

## Context

BL-257 built `BoxRecordReader`, `BoxRecordWriter`, `FixedWidthRecordReader` and `FixedWidthColumns` in Snip.Miller.Formats (ADR-0189), but nothing makes them yet: both format catalogues list `box` as not yet ported, so snip answers exit 2, and `--fixed` and `--fw` are parsed into `MillerReaderOptions.FixedWidthSpec`, which nothing reads, so snip silently reads the input as plain PPRINT. In `RecordReaderCatalogue`, `pprint` makes a `FixedWidthRecordReader` when a specification is given (null and empty both mean none, as in mlr), passing `--barred-input` so it gives upstream's error; other input formats ignore the specification. mlr keeps the columns from one input file to the next, so one `FixedWidthColumns` goes to the readers of all of a run's inputs, as `JsonListInput` does. `MillerOptionsCopy` does not copy `FixedWidthSpec`: measure whether mlr's `join -i pprint` honours it. Name the flags in `MillerAiHelp`.

## Acceptance criteria

- [x] `snip data --icsv --obox cat`, `--ibox --ojson cat` and `--box cat` give mlr 6.24.0's measured output in a unit test of the command.
- [x] `--ipprint --fw`, `--ipprint --fixed widths:...` over two files with no empty line between them, and `--fw --barred-input` give mlr 6.24.0's measured output, error text and exit code in unit tests.
- [x] `box` is in `PortedFormatNames` of both catalogues, and `MillerAiHelp` names the box and fixed-width flags.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.Formats.UnitLibrary and Snip.Miller.UnitLibrary.

## Notes

- mlr measured: `join`'s left file takes the main `--fixed` or `--fw` as well as join's own, so `MillerOptionsCopy` copies it; the left file has columns of its own.
- 556 command lines compared with mlr 6.24.0 (box in and out, fixed-width over several files, `join` with and without `-s`, redirects); 12 differ. Two are box panics snip does not copy (ADR-0189); on `--fixed` with no value mlr panics too, and snip gives the usual missing-argument error. YAML input is not ported. Seven are BL-531. One, the order of `print | "cat"` output against the records, happens without box output too (BL-532).
- ADR-0189's last bullet is out of date; BL-513 held the decisions folder, so BL-530 corrects it.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: 424660f0 57bd2eda b551f8d8 e80d84d4.
- 2026-12-22: Doing -> Done. "snip data reads and writes box and reads fixed-width PPRINT, also in join left files"

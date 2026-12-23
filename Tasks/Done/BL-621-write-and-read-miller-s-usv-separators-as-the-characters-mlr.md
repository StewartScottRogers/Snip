---
id: BL-621
title: Write and read Miller's USV separators as the characters mlr uses
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/SeparatorNames.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/SeparatorNamesTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerUsvAsvDifferentialTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordReader.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordWriter.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Csv/CsvRecordReaderTests.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Csv/CsvRecordWriterTests.cs, Documentation/Planning/Decisions/ADR-0242-a-miller-separator-byte-outside-valid-utf-8-is-held-as-a-lone-surrogate.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-621 — Write and read Miller's USV separators as the characters mlr uses

## Goal

`snip data --iusv`, `--ousv` and `--usv` read and write U+241F and U+241E as mlr 6.24.0 does.

## Context

Found in BL-422. ASV already matches mlr. USV does not: `--icsv --ousv cat` writes the three bytes of U+241F as three characters (`C3 A2 C2 90 C2 9F` instead of `E2 90 9F`), and `--iusv` finds no separators in a real USV file, both with exit 0, so the output is wrong without a word. The flags set the separator to `\xe2\x90\x9f` (`MillerSeparatorNames.UsvFs`), and `SeparatorNames.Resolve` turns each `\xNN` into one character. Go makes bytes, so a run of `\xNN` of 0x80 and above must be read together as UTF-8. The same holds for a user's `--ifs '\xe2\x90\x9f'`. Measure a run that is not valid UTF-8 (`\xff`). Input can go through standard input, so no fixture is needed.

## Acceptance criteria

- [x] `--icsv --ousv`, `--iusv --ojson`, `--usv`, `--usvlite`, `--iusv --implicit-csv-header --ocsv` and `--ijson --ousv` match mlr 6.24.0 in `MillerUsvAsvDifferentialTests`, and so do the same with `asv`.
- [x] `--ifs '\xe2\x90\x9f'` and `--ofs '\xe2\x90\x9f'` match mlr there.
- [x] A unit test pins what `SeparatorNames.Resolve` gives for `\x1f`, `\xe2\x90\x9f` and `\xff`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- `touches` widened to the CSV reader and writer and their tests, which no task in Doing names: mlr's CSV takes a separator of one byte, so once `\xe2\x90\x9f` is one character CSV has to refuse it by its bytes.
- A byte that is no part of valid UTF-8 is held as a lone surrogate (ADR-0242). It matches mlr in CSV and still differs elsewhere, because snip's text cannot carry such a byte: BL-640.
- `snip --ai-help` still calls USV and ASV unported; its file belongs to BL-629, so BL-639 follows it.
- The Miller differential run has one failure, `--ifs-regex "*"`, which is BL-587.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: be3cfb2c 88166508 105951b5 960668a0.
- 2026-12-22: Doing -> Done. USV reads and writes U+241F and U+241E as mlr 6.24.0 does, and so do separators given as UTF-8 byte escapes.

---
id: BL-256
title: Port Miller's --csv-trim-leading-space into the CSV reader
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-181]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvReaderOptions.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordReader.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Csv/CsvRecordReaderTests.cs, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue/MillerFlagFormats.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-256 — Port Miller's --csv-trim-leading-space into the CSV reader

## Goal

Snip.Miller.Formats' CSV reader trims leading white space from each field under `--csv-trim-leading-space` byte for byte as mlr 6.24.0 does.

## Context

Follow-up from BL-181, which ported the CSV reader as a hand translation of Go's `encoding/csv` (`CsvFieldReader`, ADR-0113) but left `--csv-trim-leading-space` out. Go's reader has `TrimLeadingSpace`, which skips `unicode.IsSpace` characters at the start of every field, before the quote check; Miller maps the flag onto it. Measure the pinned mlr 6.24.0 (`Get-UpstreamBinaries.ps1`, mlr.exe) before pinning output: quoted fields after spaces (`1,  "x,y"`), spaces before a bare quote, tabs, and how a parse error's column counts the trimmed spaces. Add the option to `CsvReaderOptions`.

## Acceptance criteria

- [x] `CsvReaderOptions` has a member for `--csv-trim-leading-space`, and the CSV reader trims as mlr 6.24.0 does, pinned by unit tests with measured output (unquoted, quoted and parse-error cases).
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- `touches` widened by the option's wiring (`MillerFormatSettings.cs` and its tests, `MillerAiHelp.cs`, the test helper `MillerFlagFormats.cs`): without it `snip data` accepted the flag and ignored it. No other task in Doing named them.
- Measured with mlr 6.24.0: white space is Go's `unicode.IsSpace` (U+001C-U+001F, U+180E and U+200B stay), which `char.IsWhiteSpace` matches; trimming comes before the quote check; an error's column counts the trimmed bytes; a space or tab separator is itself trimmed; CSV-lite and TSV ignore the flag.
- Miller checks for a comment again on the first parsed field (`maybeConsumeComment` in `record_reader_csv.go`), so an indented `#c` under this flag, and a quoted `"#c"` without it, is a comment: skipped, or passed without its line feed; a passed one with several fields ends in `Internal coding error detected at file record_reader_csv.go line 420`. Such a record is not counted as a row. The reader now does the same.
- Not matched here: where a passed comment lands among the records, which already differed for every format, and the batch mlr loses on that internal error. Filed as BL-516.

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a2933e41 960668a0.
- 2026-12-22: Doing -> Done. snip data --csv-trim-leading-space trims each CSV field as mlr 6.24.0 does, comments and error columns included

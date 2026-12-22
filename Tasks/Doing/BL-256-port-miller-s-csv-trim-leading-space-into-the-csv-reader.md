---
id: BL-256
title: Port Miller's --csv-trim-leading-space into the CSV reader
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-181]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvFieldReader.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvReaderOptions.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv/CsvRecordReader.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Csv/CsvRecordReaderTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-256 — Port Miller's --csv-trim-leading-space into the CSV reader

## Goal

Snip.Miller.Formats' CSV reader trims leading white space from each field under `--csv-trim-leading-space` byte for byte as mlr 6.24.0 does.

## Context

Follow-up from BL-181, which ported the CSV reader as a hand translation of Go's `encoding/csv` (`CsvFieldReader`, ADR-0113) but left `--csv-trim-leading-space` out. Go's reader has `TrimLeadingSpace`, which skips `unicode.IsSpace` characters at the start of every field, before the quote check; Miller maps the flag onto it. Measure the pinned mlr 6.24.0 (`Get-UpstreamBinaries.ps1`, mlr.exe) before pinning output: quoted fields after spaces (`1,  "x,y"`), spaces before a bare quote, tabs, and how a parse error's column counts the trimmed spaces. Add the option to `CsvReaderOptions`.

## Acceptance criteria

- [ ] `CsvReaderOptions` has a member for `--csv-trim-leading-space`, and the CSV reader trims as mlr 6.24.0 does, pinned by unit tests with measured output (unquoted, quoted and parse-error cases).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: a2933e41 960668a0.

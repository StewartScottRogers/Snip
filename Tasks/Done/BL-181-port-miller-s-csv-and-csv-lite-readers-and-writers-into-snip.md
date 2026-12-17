---
id: BL-181
title: Port Miller's CSV and CSV-lite readers and writers into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Csv, Original/Miller/Snip.Miller.Formats.UnitTests/Csv]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-181 — Port Miller's CSV and CSV-lite readers and writers into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes CSV and CSV-lite byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Cover CSV quoting (--quote-all, --quote-original where 6.24.0 accepts it, --lazy-quotes), implicit header (--implicit-csv-header), headerless output (--headerless-csv-output), ragged input (--allow-ragged-csv-input), CSV-lite's schema change blocks, the BOM, and the header/data length mismatch error.

## Acceptance criteria

- [x] CSV and CSV-lite each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [x] The quoting, implicit header, headerless output and ragged flags each have a unit test with mlr 6.24.0's measured output.
- [x] The CSV header/data length mismatch gives Miller's message as in Miller.md's Errors table, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Plan: one `Csv` folder in each of Snip.Miller.Formats.UnitLibrary and .UnitTests (inside `touches`). `CsvFieldReader` translates Go `encoding/csv`'s `readLine`/`readRecord` by hand. Measured with mlr 6.24.0, Miller's CSV parse errors are Go's own text and byte columns. `CsvRecordReader` (CSV), `CsvLiteRecordReader` (CSV-lite, built on the shared separator splitter), `CsvRecordWriter`, `CsvLiteRecordWriter`, `CsvRecordBuilder` (header/data pairing, ragged, length mismatch), and `CsvReaderOptions`/`CsvWriterOptions` for the CSV-only flags. Decisions are in ADR-0108.
- Measured (mlr 6.24.0): an empty CSV line is one empty field. A parse error after a whole field ends the record there (`1,x"y"z` → `2 != 1`); one before any field is Go's message. The CSV mismatch error says `row N`, counting records (comments not counted). CSV-lite says `line N`, counting physical lines (comments counted). CSV-lite never dequotes or quotes, and ignores `--quote-all`. `--quote-original` is accepted and changes nothing, so no member exists for it. CSV writer: names must match the header positionally, else `mlr: CSV schema change: first keys "a,b"; current keys "b,a"` (joined with OFS) then `mlr: exiting due to data error`; both lines go into one MillerFormatException. Missing trailing fields are written empty and extra ones as they are. It quotes only on OFS, `"`, CR, LF. CSV refuses an IFS/OFS of more than one character and an IRS/ORS that is not LF or CR/LF, with Miller's messages. A passed CSV comment is written as it is; CSV-lite adds a line feed.
- The mismatch error needs the file name: the readers have a `ReadRecords(input, comments, fileName)` overload. The interface method uses `(stdin)`.
- Platform check: every test works on in-memory strings with explicit `\n`/`\r\n`, so nothing depends on the OS.
- Fast tests: the full `dotnet test --filter "TestCategory!=Integration"` run had 13 failures in Snip.Csvkit.Agate.UnitTests, which this task does not touch. They pass alone (718/718), and BL-245 already covers that flaky project. Snip.Miller.Formats.UnitTests: 347 passed. Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary: 0 failing members.
- Follow-up filed: BL-251 (`--csv-trim-leading-space`).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b643f890 f57df251 ee209b9b 960668a0.
- 2026-12-17: Doing -> Done. Snip.Miller.Formats reads and writes CSV and CSV-lite byte for byte as mlr 6.24.0 does

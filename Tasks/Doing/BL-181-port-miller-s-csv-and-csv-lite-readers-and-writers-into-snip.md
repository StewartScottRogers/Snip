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
completed:
---
# BL-181 — Port Miller's CSV and CSV-lite readers and writers into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes CSV and CSV-lite byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Cover CSV quoting (--quote-all, --quote-original where 6.24.0 accepts it, --lazy-quotes), implicit header (--implicit-csv-header), headerless output (--headerless-csv-output), ragged input (--allow-ragged-csv-input), CSV-lite's schema change blocks, the BOM, and the header/data length mismatch error.

## Acceptance criteria

- [ ] CSV and CSV-lite each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [ ] The quoting, implicit header, headerless output and ragged flags each have a unit test with mlr 6.24.0's measured output.
- [ ] The CSV header/data length mismatch gives Miller's message as in Miller.md's Errors table, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b643f890 f57df251 ee209b9b 960668a0.

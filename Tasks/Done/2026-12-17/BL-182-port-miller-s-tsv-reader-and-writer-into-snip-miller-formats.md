---
id: BL-182
title: Port Miller's TSV reader and writer into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Tsv, Original/Miller/Snip.Miller.Formats.UnitTests/Tsv]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-182 — Port Miller's TSV reader and writer into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes TSV byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Cover TSV's backslash escapes (\t, \n, \\), implicit header, headerless output, ragged input and the header/data length mismatch error.

## Acceptance criteria

- [x] TSV reads and writes the fixtures of its unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [x] TSV's implicit header, headerless output, ragged input and length mismatch error each have a unit test with mlr 6.24.0's measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Delivered `Tsv/TsvFormat.cs`, `TsvFieldCodec.cs`, `TsvInputOptions.cs`, `TsvRecordReader.cs`, `TsvRecordWriter.cs` and three test classes in `Snip.Miller.Formats.UnitTests/Tsv`. Every expected output was measured with the pinned mlr 6.24.0 (`--itsv --odkvp`, `--itsv --otsv`, `--idkvp --otsv`, with `--allow-ragged-csv-input`, `--implicit-tsv-header`, `--headerless-csv-output`, comments and altered separators).
- Decision (ADR-0111): the TSV-only flags stay in the `Tsv` folder (`TsvInputOptions`, a `headerlessOutput` writer argument) rather than widening the shared Abstractions outside this task's touches; the reader takes the input name through an overload, `(stdin)` by default. The hub (BL-187) must print mlr's second line `mlr: exiting due to data error` after a writer's schema-change error.
- Measured behaviours worth knowing: the header is not unescaped; an empty line has zero fields (an empty record under a zero-width header); implicit header skips empty lines; the writer has no schema-change blocks, it pads records whose names are a prefix of the header and fails on any other mismatch.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary: 0 failing members. Full build clean, all 61 fast test projects green (Snip.Miller.Formats.UnitTests 293). Tests use in-memory strings only, platform-neutral, so Linux and macOS CI should match.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ae276a5a 3ca4a452 960668a0.
- 2026-12-17: Doing -> Done. Snip.Miller.Formats reads and writes TSV byte for byte as mlr 6.24.0 does

---
id: BL-527
title: Bound what a .gz file may decompress to in csvkit's input layer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-236]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-527 — Bound what a .gz file may decompress to in csvkit's input layer

## Goal

A small `.gz` file that decompresses to gigabytes ends in `MemoryError` instead of taking memory until .NET fails.

## Context

`CsvkitInputFile.Gunzip` copies `GZipStream` into a `MemoryStream` with no limit of its own. BL-236 gave `.bz2` and `.xz` one: `CompressedFile.MaximumDecompressedLength`, kept by `DecompressedOutput` (`Input/Decompression`, ADR-0091). Give `.gz` the same limit and error.

## Acceptance criteria

- [ ] A unit test with a small limit shows that a `.gz` file longer than it raises `MemoryError` before the rest is decompressed.
- [ ] ADR-0091's bullet on `.gz` states the limit.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e899af2b 3fa12354 a7d6ebd3.

---
id: BL-236
title: Port bzip2 and xz decompression into Snip.Csvkit.Arguments' input layer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-144]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-236 — Port bzip2 and xz decompression into Snip.Csvkit.Arguments' input layer

## Goal

A csvkit tool reads a `FILE` ending in `.bz2` or `.xz` decompressed, as csvkit 2.2.0's `_open_input_file` does with `bz2.open` and `lzma.open`, instead of raising `NotImplementedError`.

## Context

BL-144 added the input layer (`Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs`, ADR-0091) with `.gz` through `GZipStream`; the BCL has no bzip2 or xz decoder, so `.bz2` and `.xz` raise `NotImplementedError` in `CsvkitInputFile.Decompress`. Build both decoders by hand (BCL only, no package) under `Input/Decompression`, each in its own file, from the bzip2 and xz/LZMA2 format specifications, and wire them into `Decompress`. Errors carry Python's names: `OSError: Invalid data stream` for bad bzip2 data, `lzma.LZMAError: Input format not supported by decoder` for bad xz data, `EOFError: Compressed file ended before the end-of-stream marker was reached` for truncated input. Update ADR-0091's bullet on `.bz2` and `.xz` when done.

## Acceptance criteria

- [ ] Unit tests decompress small `.bz2` and `.xz` fixtures (bytes in the test, multi-stream included) through `CsvkitInputFile.Lines`.
- [ ] Unit tests pin the Python exception type and message for corrupt and truncated `.bz2` and `.xz` input.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 1876dd7b 2392f4bb a7d6ebd3.

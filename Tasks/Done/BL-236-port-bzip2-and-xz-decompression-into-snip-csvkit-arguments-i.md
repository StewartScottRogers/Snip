---
id: BL-236
title: Port bzip2 and xz decompression into Snip.Csvkit.Arguments' input layer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-144]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests/CsvpyToolTests.cs, Documentation/Planning/Decisions/ADR-0091-csvkit-tools-open-their-input-in-snip-csvkit-arguments-input.md, Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-236 — Port bzip2 and xz decompression into Snip.Csvkit.Arguments' input layer

## Goal

A csvkit tool reads a `FILE` ending in `.bz2` or `.xz` decompressed, as csvkit 2.2.0's `_open_input_file` does with `bz2.open` and `lzma.open`, instead of raising `NotImplementedError`.

## Context

BL-144 added the input layer (`Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs`, ADR-0091) with `.gz` through `GZipStream`; the BCL has no bzip2 or xz decoder, so `.bz2` and `.xz` raise `NotImplementedError` in `CsvkitInputFile.Decompress`. Build both decoders by hand (BCL only, no package) under `Input/Decompression`, each in its own file, from the bzip2 and xz/LZMA2 format specifications, and wire them into `Decompress`. Errors carry Python's names: `OSError: Invalid data stream` for bad bzip2 data, `lzma.LZMAError: Input format not supported by decoder` for bad xz data, `EOFError: Compressed file ended before the end-of-stream marker was reached` for truncated input. Update ADR-0091's bullet on `.bz2` and `.xz` when done.

## Acceptance criteria

- [x] Unit tests decompress small `.bz2` and `.xz` fixtures (bytes in the test, multi-stream included) through `CsvkitInputFile.Lines`.
- [x] Unit tests pin the Python exception type and message for corrupt and truncated `.bz2` and `.xz` input.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- `touches` widened: csvpy's test pinned the old `NotImplementedError`, the licences of libbz2 and liblzma had to be recorded, and Context asks for ADR-0091's bullet. BL-513, in Doing, names the whole `Documentation/Planning/Decisions` folder; only ADR-0091 changes here.
- Text that is not xz raises `Input format not supported by decoder` as Context says; damaged xz data raises liblzma's own `Corrupt input data` or `Invalid or unsupported options`. The type is `_lzma.LZMAError`, its qualified name in CPython, which csvkit prints as `LZMAError`.
- Not covered, filed: the Delta and branch filters (BL-516) and a limit for `.gz` (BL-517).

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 1876dd7b 2392f4bb a7d6ebd3.
- 2026-12-22: Doing -> Done. csvkit tools read .bz2 and .xz files, with Python's errors for bad, truncated and oversized input

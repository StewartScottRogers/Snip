---
id: BL-527
title: Bound what a .gz file may decompress to in csvkit's input layer
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-236]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/Decompression, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/PythonStrings.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/PythonStringsTests.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0091-csvkit-tools-open-their-input-in-snip-csvkit-arguments-input.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-527 — Bound what a .gz file may decompress to in csvkit's input layer

## Goal

A small `.gz` file that decompresses to gigabytes ends in `MemoryError` instead of taking memory until .NET fails.

## Context

`CsvkitInputFile.Gunzip` copies `GZipStream` into a `MemoryStream` with no limit of its own. BL-236 gave `.bz2` and `.xz` one: `CompressedFile.MaximumDecompressedLength`, kept by `DecompressedOutput` (`Input/Decompression`, ADR-0091). Give `.gz` the same limit and error.

## Acceptance criteria

- [x] A unit test with a small limit shows that a `.gz` file longer than it raises `MemoryError` before the rest is decompressed.
- [x] ADR-0091's bullet on `.gz` states the limit.
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- `touches` widened: the reader is new files in `Input/Decompression`, ADR-0091 is named by a criterion, `PythonStrings` holds the bytes `repr`
  a `BadGzipFile` message shows, and the library's `CLAUDE.md` attributes `Lib/gzip.py`.
- `GZipStream` was replaced, not wrapped: measured on .NET 10.0.16, `DeflateStream` accepts a body that ends early without an error, and
  a body's end cannot be read from it. `GzipFileDecoder` follows CPython 3.14.11's `Lib/gzip.py` for members, padding, trailing data, header fields, CRC and length.
- No Python ran: every rule and message was read from `Lib/gzip.py` and `Objects/bytesobject.c` at v3.14.11 and pinned in unit tests.
- Two older tests pinned what Python does not do and were corrected from that source: `repr` of `'` and of a backslash in the `BadGzipFile` text, and a six-byte
  file expected to be `zlib.error`, which is `EOFError` in Python; the test now uses a corrupt body after a whole header.
- Memory: the buffer doubles only up to the limit. A file within the limit is then copied once into the array that is decoded, as for `.bz2` and `.xz`.
- The text of `zlib.error` is still fixed, not zlib's own: BL-754.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e899af2b 3fa12354 a7d6ebd3.
- 2026-12-23: Doing -> Done. A .gz file that decompresses past the limit raises MemoryError, and its members, padding and damage are read as Lib/gzip.py reads them.

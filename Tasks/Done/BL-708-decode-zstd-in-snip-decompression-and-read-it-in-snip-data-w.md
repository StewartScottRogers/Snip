---
id: BL-708
title: Decode zstd in Snip.Decompression and read it in snip data with --zstdin and .zst
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-707]
touches: [Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Shared/Decompression/Snip.Decompression.UnitLibrary, Shared/Decompression/Snip.Decompression.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerCompressedInputDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-708 — Decode zstd in Snip.Decompression and read it in snip data with --zstdin and .zst

## Goal

`snip data` reads zstd input with `--zstdin` and from names ending in `.zst`, through a decoder in `Shared/Decompression`.

## Context

Planned in BL-426. Low priority: the flag answers clearly that it is not ported, and once `--prepipe` works (BL-702) `--prepipe 'zstd -dc'` does the same job.

.NET 10 has no zstd, and `Shared/Decompression` decodes bzip2, xz and `.lzma` but not zstd. A package needs Stewart and is not asked for: write the decoder by hand from RFC 8878, beside the others, giving segments as `Bzip2Decoder` does. If any code is translated instead, first record that source's licence (ADR-0003).

Measured with mlr 6.24.0 (`p` holds `a=1` and `a=2`):

- `cat p.zst`, `--zstdin cat sx` and `--zstdin cat < sx` print both records.
- Two frames in one file are both read. Rubbish after a frame is ignored, exit 0.
- Not zstd (`--zstdin cat p`), an empty file and a file cut short print no records and exit 0.
- Not measured: a damaged block, a wrong checksum, a skippable frame, a frame that needs a dictionary. Measure them before pinning.

Memory: the data is hostile. A frame declares its window; mlr's decoder (klauspost/compress 1.20.5) refuses one over 512 MiB, read from its source and not measured. Never allocate by a declared size: let the window grow with what was written, as the LZMA decoder's does, and refuse more than that limit with `CompressedDataError.WindowTooLarge`. Bound the tables a block may ask for as RFC 8878 does.

Test files: Node's `zlib.zstdCompressSync` makes them; keep the bytes in the test, not a tool.

## Acceptance criteria

- [x] Unit tests decode raw, RLE and compressed blocks, each literals and sequence table mode, repeated offsets, several frames, a skippable frame and a checksum.
- [x] Unit tests pin that a frame declaring a window over the limit is refused, and that one declaring a large window with little data allocates no more than it writes.
- [x] `MillerCompressedInputDifferentialTests` compares the measured cases above with mlr byte for byte.
- [x] `--zstdin` is gone from `MillerUnportedOptions`, `.zst` files are read, and `snip --ai-help` says so.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Decompression.UnitLibrary and Snip.Miller.UnitLibrary.

## Notes

- `touches` widened (no other task in Doing names these): `LzmaWindow` became `SlidingWindow`, shared with zstd, and `CompressedDataError` gained five values; `--zstdin` was the last unported main flag, so `MillerUnportedOptions` and the help code that stopped at such a flag were removed.
- Measured with mlr 6.24.0: a wrong checksum gives every record and then `CRC check failed`; a cut checksum gives none of the last block; a skippable frame is passed over; a dictionary ID other than 0 is `unknown dictionary`; CSV never ends on damaged zstd input, as with gzip.
- ADR-0558.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: c9afef0a ce90574a 803ef1f6 1748a31b 85cdaaee.
- 2026-12-27: Doing -> Done. snip data reads zstd with --zstdin and from .zst names, as mlr does

# ADR-0558 — Zstandard is decoded by hand from RFC 8878, with mlr's 512 MiB window limit

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-708)

## Context

`mlr` reads zstd with `--zstdin` and from names ending in `.zst`, through klauspost/compress. .NET 10 has no zstd, and a package
needs Stewart. The data is hostile: a frame declares its window and its size, and a block describes its own tables.

## Decision

- `ZstdDecoder` in `Shared/Decompression` is written from RFC 8878. No source is translated.
- A window over 512 MiB is refused, as mlr refuses it. No memory is taken by a declared size: the window, the one shared with
  LZMA (`SlidingWindow`), grows with what is written.
- A frame that names a dictionary is refused. There is no way to give mlr one.
- A block is given once all of it is decoded. The last block is given once the checksum's bytes are read and before they are
  compared, which is what was measured with mlr: a frame whose checksum is cut off gives none of its last block, and one whose
  checksum is wrong gives everything and then fails.
- `snip data` reports mlr's measured message for damage outside a block. For damage inside a block, where klauspost/compress has
  a message per check, it reports `corrupted input`.
- `-I` still refuses `.zst` files (ADR-0329).

## Consequences

- `--zstdin` was the last main flag not ported, so `MillerUnportedOptions` and the help code that stopped at such a flag are
  gone. This replaces the last sentence of the second point of ADR-0551's decision: a run that uses `--zstdin` reads zstd.

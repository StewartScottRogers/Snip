# ADR-0307 — snip data decodes gzip and zlib input with its own port of Go's inflate

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-701)

## Context

BL-701 planned gzip and zlib input over `System.IO.Compression`. mlr 6.24.0 reads them with Go's `compress/gzip` and
`compress/zlib`. What it prints depends on three things: where the deflate data ends, every byte before damaged data, and which check failed.

Measured on .NET 10.0.405 with `DeflateStream` and `GZipStream`:

- Data cut short ends without an error. mlr says `unexpected EOF` for JSON, YAML and XTAB.
- At a wrong checksum, or damage in the middle, the text decoded in that read is lost. mlr prints the records in it.
- After the last block the base stream stands past the end of the deflate data (12,906 for 12,894), and nothing gives the true position.
  So the checksum, a second member and rubbish after it cannot be read separately. .NET 11 seeks back, but only on a stream that can seek,
  and standard input cannot.

## Decision

- `Snip.Miller.Decompression.UnitLibrary` holds a C# port of Go's `compress/flate` decoder and the framing of `compress/gzip` and
  `compress/zlib`, read at tag go1.25.0 (BSD-3-Clause, the licence recorded in ADR-0121), with CRC-32 and Adler-32.
- It reads `Snip.Decompression`'s `CompressedInput` and gives segments, as `Bzip2Decoder` does. A segment never waits for the check after
  it, so damaged data gives the text before it and then the error, in Go's words.
- It holds one 64 KiB window however long the data is, and takes members in a loop.
- It is Miller's own and not in `Shared/`: the messages, the 512-byte limit on header names and the treatment of what follows the data are Go's.
- bzip2 stays with `Bzip2Decoder`. It does not say which check failed, so that part of Go's message is left out (`KnownDifferences.txt`).

## Consequences

Damaged gzip and zlib input was compared with the pinned mlr for ten formats, with the differences `KnownDifferences.txt` lists.
Decoding is managed code and slower than the runtime's native zlib; how much was not measured. When `Shared/Decompression` needs
deflate for another port, the decoder can move there, and the framing stays here.

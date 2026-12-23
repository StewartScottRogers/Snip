# ADR-0234 — bzip2 and xz are decoded as streams in the shared Snip.Decompression

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-603)

## Context

csvkit's port has hand-built bzip2, xz and LZMA decoders (ADR-0091), as the BCL has none. `snip disk` needs them for
`.tar.bz2` and `.tar.xz` (ADR-0215), and one port may not reference another (ADR-0004). The two want different things:
csvkit reads a whole file and prints Python's errors; gdu reads a block at a time, refuses an xz file that asks for too
large a window, and needs to know only that data is damaged. The old decoders kept the whole text in memory.

## Decision

- **`Shared/Decompression/Snip.Decompression.UnitLibrary` holds the decoders**, moved from
  `Snip.Csvkit.Arguments`' `Input/Decompression`, which ADR-0091 names as their place.
- **A decoder decodes one stream** from a `CompressedInput` and gives its text as segments
  (`IEnumerable<ReadOnlyMemory<byte>>`), about 64 KiB each and valid until the next is asked for. C#'s iterators keep the
  decoders written as straight loops. `DecompressedStream` reads segments as a `Stream`.
- **What follows a stream is the port's decision**, since upstreams differ on further streams, padding and other data.
  csvkit keeps Python's rules in `CompressedFile`.
- **Errors say what is wrong, not how to print it**: a `CompressedDataException`, an `IOException`, with a
  `CompressedDataError`. csvkit turns each into Python's exception. Every byte decoded before bad data is given first,
  because Python's rule for data after a stream depends on how much there was. A `DecompressedStream` that failed fails
  again on every later read, so damaged data never reads as a whole file.
- **Memory is bounded however long the text is**: 64 KiB of input, one bzip2 block (3.6 MB), and for LZMA a ring that
  grows with what is written up to the declared window. `XzDecoder` takes the largest window to accept and refuses a block
  that declares more before allocating. Without one, a match farther back than 1 GiB is refused, as an array cannot hold
  the 4 GiB that the format allows; csvkit stops at 1 GiB of text, before that can happen.
- **An xz stream's block sizes are kept as totals and a SHA-256**, as liblzma's `index_hash.c` does, not as a list that
  grows with the file.

## Consequences

- csvkit holds a file's text and also the window, up to 64 MiB for files `xz` writes with its presets.
- csvkit's answers are unchanged, with one exception on doubly damaged xz files: when an index disagrees with the blocks
  without exceeding their totals and is also cut off, the answer is now `EOFError`, not `Corrupt input data`.
- A block's text is given before its checksum is read, as by any streaming decoder. A port that must not act on damaged
  data reads to the end first.

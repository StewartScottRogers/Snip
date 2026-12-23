# Snip.Miller.Decompression.UnitLibrary

Decodes gzip (`GzipDecoder`) and zlib (`ZlibDecoder`) input for `snip data` as mlr 6.24.0's Go libraries do (ADR-0307).
Part of the Miller port behind `snip data`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Rules

- `System.IO.Compression` does not replace `DeflateDecoder`: on .NET 10 it drops up to a buffer of text before damaged data, takes data
  cut short for whole, and does not say where the deflate data ended. ADR-0307 has the measurements.
- The error messages are Go's, byte for byte: mlr prints them. Data cut short is `CompressedDataException` with `Truncated`, which the
  caller words. Every byte before the damage is given first.
- The data is hostile. Never allocate by a size that the data declares, never call a method once per member or block, and make every
  loop read input or write output. One 64 KiB window and two code tables are held, however long the data is.
- A byte is read only when a bit of it is needed, so the position after the data is exact and the offsets in errors are Go's.
- A probe outside the repository may run on a newer .NET, whose `DeflateStream` behaves otherwise: put `global.json` beside it.

## Licence and attribution

`DeflateDecoder`, `DeflateCodeTable`, `DeflateBitReader`, `GzipDecoder` and `ZlibDecoder` follow Go's `compress/flate`,
`compress/gzip` and `compress/zlib` (read at tag go1.25.0), rewritten in C#. Go is under the BSD 3-Clause licence, recorded in ADR-0121:
`Copyright 2009 The Go Authors.` Whatever ships this library carries that notice, the three conditions and the disclaimer.

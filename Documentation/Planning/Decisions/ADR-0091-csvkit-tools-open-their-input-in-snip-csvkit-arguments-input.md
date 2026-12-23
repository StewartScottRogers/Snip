# ADR-0091 — csvkit tools open their input in Snip.Csvkit.Arguments' Input layer

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-144)

## Context

csvclean was the first csvkit tool to be ported (BL-144). Like every tool that does not override
`f`, it reads `self.input_file`, which `CSVKitUtility.run` opens through `_open_input_file` and
`LazyFile` (csvkit 2.2.0 `csvkit/cli.py` lines 32-70 and 268-294). It reads standard input
reconfigured to `-e`, or the file, opened lazily in text mode with `gzip`, `bz2`, `lzma` or
`zstandard` picked by its extension, with every NUL removed from each line. No task covered this
shared layer, and no csvkit installation exists to measure (ADR-0066).

## Decision

- The layer lives in `Snip.Csvkit.Arguments` under `Input/`, beside `Common/`, so every csvkit tool
  library uses it: `CsvkitInputFile` (the input file), `PythonCodecs` (codec lookup and strict
  decoding), `PythonStrings` (`repr`, `str.split` whitespace) and `CsvkitToolEnvironment` (the
  environment, terminal state and the file-opening seam a tool's entry point takes).
- A file is opened only when its lines are first read, as `LazyFile` does, so argument errors come
  before a missing file. It is read whole, decoded strictly, read in universal newlines mode
  (`\r\n` and `\r` read as `\n`, CPython's `newline=None`), and NULs are removed from each line.
- Standard input is the text the host gives (`SnipInvocation.Input`), so `-e` applies to files
  only. Its lines end only at `\n`, as CPython reads `sys.stdin` on POSIX (`newline="\n"`); the
  oracle's Windows behaviour (universal newlines) is not followed.
- Codec names are normalised as Python does (lower case, `_` and spaces as `-`). `utf-8-sig`,
  `utf-16` and `utf-32` handle their byte-order marks as Python's codecs do; the common UTF and
  Latin-1 aliases are mapped by hand; any other name goes to .NET's `Encoding.GetEncoding`
  (with the code pages provider, `cpNNNN` as code page NNNN). An unknown name raises
  `LookupError: unknown encoding: <name>`. Bytes the codec rejects raise .NET's
  `DecoderFallbackException`, which the handler reports as Python's `UnicodeDecodeError` hint.
  Because the whole file is decoded at once, a decoding error in a large file is reported before
  any output, where Python reports it after the rows it decoded first.
- `.gz` is decompressed member by member as CPython 3.14.11's `Lib/gzip.py` does (BL-527, 2026-12-23), each
  body through a `DeflateStream`. `GZipStream` would ignore data after a member and a file that ends early.
  - Members are joined and zero bytes after one are skipped. Other data after one, or a file that does not start
    with the gzip magic, raises `gzip.BadGzipFile: Not a gzipped file (b'..')`; so do, with their own messages, another
    compression method, a wrong CRC and a wrong length. A file that ends inside a member raises `EOFError`.
  - A corrupt body raises `zlib.error` with one fixed text, since .NET does not say what zlib found.
  - The limit is that of `.bz2` and `.xz` below: a file whose members together decompress to more than 1,073,741,791 bytes
    raises `MemoryError`, and nothing after that point is decompressed. The length a member stores is only compared.
  - `DeflateStream` does not tell where a body ended. Bodies are given to it in blocks of 512 bytes, and one that ends within a
    block is inflated a second time with that block given byte by byte. A file of one member with nothing after it is inflated once.
- `.zst` is read as plain text, since `zstandard` is an optional extra a plain install lacks.
- `.bz2` and `.xz` are decompressed by hand-built decoders under `Input/Decompression` (BL-236,
  2026-12-22), since the BCL has none. They follow libbz2 1.0.8's `decompress.c` and liblzma 5.8.4's
  decoders, whose licences `Documentation/Product/Upstreams/Csvkit.md` records:
  - Streams follow one another as in CPython 3.14.11's `DecompressReader`: data after the first stream
    that is no stream is ignored, a damaged or truncated later stream is an error, and an empty file is
    `EOFError`. The error types are `OSError`, `_lzma.LZMAError` and `EOFError` with Python's messages.
  - A `.xz` file may hold the older `.lzma` format, as `lzma.open`'s `FORMAT_AUTO` allows. So the zero
    padding xz permits after a stream is read as `.lzma` data, and mostly ends in `EOFError`, as in
    Python. lzip data is refused, as by the liblzma 5.2.5 CPython's Windows build carries.
  - Files that use xz's Delta or branch (BCJ) filters raise `NotImplementedError` until they are ported.
  - The files are untrusted. Memory grows with the bytes decoded, never with a size a header declares
    (LZMA's window is the output itself; a bzip2 block takes at most 3.6 MB), every step of work reads
    input or writes output, and a file that decompresses to more than 1,073,741,791 bytes, the most
    characters a .NET string holds, raises `MemoryError`, where Python would read on in pieces.
- Opening errors carry Python's names and errno text: `FileNotFoundError` (`[Errno 2]`),
  `PermissionError` (`[Errno 13]`) and `IsADirectoryError` (`[Errno 21]`, POSIX's answer; ADR-0304 replaces it on Windows).

## Consequences

Each tool library takes the arguments after its name, standard input, output and error and a
`CsvkitToolEnvironment`, with an overload that uses `CsvkitToolEnvironment.FromProcess()`, so
`snip csv` registers it with one line (BL-156). The reader keyword arguments are extracted inside
the exception handler, so an `OverflowError` from `-z` prints the handler's line where csvkit,
whose handler is not yet installed at that point, prints a full traceback.
